# Build + pack + prove the package works. The GitHub workflows only call this, so you can run exactly the same thing locally:
#
#   pwsh scripts/ci-smoke.ps1 [-Version 0.1.0] [-RunConformance] [-Launch]
#
#   1. publishes examples/Hello, examples/Playground and tests/Conformance (NativeAOT) and checks each is ONE exe
#   2. packs the NuGet package into .temp/nupkg
#   3. builds a blank app that references ONLY that package and checks it is ONE exe too
#   -Launch           starts that app for a few seconds (needs a desktop session)
#   -RunConformance   runs the Conformance suite and fails when any test fails (skips do not count)

param(
    [string]$Version,
    [switch]$RunConformance,
    [switch]$Launch,
    # CI: a failing -Launch or -RunConformance becomes a warning annotation instead of failing the run
    [switch]$SoftFail,
    # skip publishing examples/Hello and examples/Playground (the package and the blank consumer app are still built)
    [switch]$SkipExamples,
    # skip publishing tests/Conformance, and so also running it
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$temp = Join-Path $root '.temp'
$feed = Join-Path $temp 'nupkg'
$csproj = Join-Path $root 'Native2WebForms.csproj'

function Step($text) { Write-Host "`n=== $text" -ForegroundColor Cyan }
function Fail($text) { Write-Host "FAIL: $text" -ForegroundColor Red; exit 1 }
function Problem($text) { if ($SoftFail) { Write-Host "::warning::$text" } else { Fail $text } }
function Run($what, [scriptblock]$cmd) { & $cmd; if ($LASTEXITCODE -ne 0) { Fail "$what (exit code $LASTEXITCODE)" } }

# NativeAOT needs vswhere on PATH to find the C++ linker
if (-not (Get-Command vswhere -ErrorAction SilentlyContinue)) {
    $vs = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
    if (Test-Path $vs) { $env:PATH = "$vs;$env:PATH" }
}

if (-not $Version) { $Version = [regex]::Match((Get-Content $csproj -Raw), '<Version>([^<]+)</Version>').Groups[1].Value }
if (-not $Version) { Fail 'could not read <Version> from Native2WebForms.csproj' }
Write-Host "Native2WebForms $Version   dotnet $(dotnet --version)"

function Assert-SingleExe($folder, $exeName) {
    if (-not (Test-Path (Join-Path $folder $exeName))) { Fail "$exeName missing in $folder" }
    $files = @(Get-ChildItem $folder -Recurse -File)
    $size = [math]::Round((Get-Item (Join-Path $folder $exeName)).Length / 1MB, 1)
    if ($files.Count -ne 1) { Fail "$folder should hold only $exeName but has: $(($files.Name) -join ', ')" }
    if ($size -lt 10) { Fail "$exeName is only $size MB, that is not a NativeAOT build" }
    Write-Host "  ok  $exeName  $size MB, nothing else next to it"
}

# ---- 1. the repo's own projects ----
Step 'publish examples and tests (NativeAOT)'
$toPublish = @()
if (-not $SkipExamples) { $toPublish += 'examples/Hello', 'examples/Playground' }
if (-not $SkipTests) { $toPublish += 'tests/Conformance' }
if ($toPublish.Count -eq 0) { Write-Host '  skipped (-SkipExamples and -SkipTests): only the package is built' }
if ($RunConformance -and $SkipTests) { Write-Host '  note: -RunConformance is ignored because -SkipTests was given' }
foreach ($rel in $toPublish) {
    $name = Split-Path $rel -Leaf
    Run "publish $rel" { dotnet publish (Join-Path $root $rel) -c Release "-p:Version=$Version" --nologo -clp:ErrorsOnly }
    Assert-SingleExe (Join-Path $temp "artifacts\publish\$name\release_win-x64") "$name.exe"
}

# ---- 2. the package ----
Step 'pack'
if (Test-Path $feed) { Remove-Item $feed -Recurse -Force }
Run 'pack' { dotnet pack $csproj -c Release -o $feed "-p:Version=$Version" --nologo -clp:ErrorsOnly }
$nupkg = Get-ChildItem $feed -Filter "Native2WebForms.$Version.nupkg" | Select-Object -First 1
if (-not $nupkg) { Fail "Native2WebForms.$Version.nupkg was not produced" }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($nupkg.FullName)
$entries = $zip.Entries.FullName; $zip.Dispose()
foreach ($need in 'build/Native2WebForms.props', 'build/Native2WebForms.targets', 'buildTransitive/Native2WebForms.props', 'lib/net10.0-windows7.0/Native2WebForms.dll', 'README.md', 'THIRD-PARTY-NOTICES.txt') {
    if ($entries -notcontains $need) { Fail "package is missing $need" }
}
if ($entries | Where-Object { $_ -match '\.(lib|exe)$|WebView2Loader' }) { Fail 'package must not contain native binaries (the loader is fetched at build time)' }
Write-Host "  ok  $($nupkg.Name)  $([math]::Round($nupkg.Length / 1KB)) KB, $($entries.Count) entries, no native binaries"

# ---- 3. a blank app that references only the package ----
Step 'consumer app built from the package only'
# outside the repo on purpose: inside it, the repo's Directory.Build.props would change where the app builds
$consumerRoot = Join-Path ([IO.Path]::GetTempPath()) 'n2wf-consumer'
$app = Join-Path $consumerRoot 'App'
if (Test-Path $consumerRoot) { Remove-Item $consumerRoot -Recurse -Force }
New-Item -ItemType Directory -Force $app | Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <PublishAot>true</PublishAot>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Native2WebForms" Version="$Version" />
  </ItemGroup>
</Project>
"@ | Set-Content (Join-Path $app 'App.csproj') -Encoding utf8
@'
using Microsoft.Web.WebView2.WinForms;

namespace App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var form = new Form { Text = "Package consumer smoke test", Width = 600, Height = 400 };
        var web = new WebView2 { Dock = DockStyle.Fill };
        form.Controls.Add(web);
        form.Shown += async (_, _) =>
        {
            await web.EnsureCoreWebView2Async();
            web.NavigateToString("<h2>hello from the package</h2>");
        };
        Application.Run(form);
    }
}
'@ | Set-Content (Join-Path $app 'Program.cs') -Encoding utf8

# make sure the fresh package is used, not an older copy of the same version in the global NuGet cache
$cached = Join-Path $env:USERPROFILE ".nuget\packages\native2webforms\$Version"
if (Test-Path $cached) { Remove-Item $cached -Recurse -Force }
Push-Location $app
try { Run 'publish consumer app' { dotnet publish -c Release "-p:RestoreAdditionalProjectSources=$feed" --nologo -clp:ErrorsOnly } } finally { Pop-Location }
$pub = Join-Path $app 'bin\Release\net10.0-windows\win-x64\publish'
Assert-SingleExe $pub 'App.exe'

if ($Launch) {
    Step 'launch the consumer app'
    $p = Start-Process (Join-Path $pub 'App.exe') -PassThru
    Start-Sleep 12
    $alive = -not $p.HasExited
    $web = (Get-CimInstance Win32_Process -Filter "ParentProcessId=$($p.Id)" -ErrorAction SilentlyContinue | Where-Object { $_.Name -eq 'msedgewebview2.exe' }) -ne $null
    if ($alive) { Stop-Process -Id $p.Id -Force }
    if (-not $alive) { Problem 'the consumer app exited by itself' }
    else { Write-Host "  ok  app stayed up; WebView2 process started: $web" }
}

# ---- 4. the Conformance suite ----
if ($RunConformance -and -not $SkipTests) {
    Step 'Conformance suite'
    $exe = Join-Path $temp 'artifacts\publish\Conformance\release_win-x64\Conformance.exe'
    $out = Join-Path $temp 'conformance.txt'
    if (Test-Path $out) { Remove-Item $out -Force }
    $p = Start-Process $exe -ArgumentList '--out', "`"$out`"" -PassThru
    $problem = $null
    if (-not $p.WaitForExit(600000)) { Stop-Process -Id $p.Id -Force; $problem = 'Conformance did not finish within 10 minutes' }
    elseif (-not (Test-Path $out)) { $problem = 'Conformance wrote no result file' }
    else {
        $lines = Get-Content $out
        $lines | Where-Object { $_ -match '^(FAIL|SKIP|DONE|WATCHDOG)' } | ForEach-Object { Write-Host "  $_" }
        $done = $lines | Where-Object { $_ -match '^DONE' } | Select-Object -Last 1
        if (-not $done) { $problem = 'Conformance never reached its DONE line (crashed or hung)' }
        elseif ($done -notmatch 'fail=0\b') { $problem = "Conformance reported failures: $done" }
    }
    if ($problem) { Problem $problem }
}

Write-Host "`nALL GOOD  Native2WebForms $Version  ($($nupkg.FullName))" -ForegroundColor Green
