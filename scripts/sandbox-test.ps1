# Prepares a Windows Sandbox run of the published example apps on a clean Windows (no .NET, no C++ tools).
#
#   1. publish the apps:    dotnet publish -c Release   (in examples/Hello, examples/Playground, tests/Conformance)
#   2. run this script:     pwsh scripts/sandbox-test.ps1
#   3. double-click:        .temp/sandbox/n2wf.wsb
#
# Inside the sandbox it records what is (not) installed, runs the Conformance suite and writes the results to
# .temp/sandbox/out/ on this machine, then opens Hello and Playground so you can click around.

$root    = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root '.temp\artifacts\publish'
$sandbox = Join-Path $root '.temp\sandbox'
$out     = Join-Path $sandbox 'out'

foreach ($app in 'Hello', 'Playground', 'Conformance') {
    $exe = Join-Path $publish "$app\release_win-x64\$app.exe"
    if (-not (Test-Path $exe)) { throw "Missing $exe - publish $app first (dotnet publish -c Release)." }
}
New-Item -ItemType Directory -Force $sandbox, $out | Out-Null
Get-ChildItem $out -File -ErrorAction SilentlyContinue | Remove-Item -Force

$runScript = @'
$out = 'C:\n2wf\out'
$report = Join-Path $out 'sandbox-report.txt'
function Log($text) { $text | Out-File $report -Append -Encoding utf8 }

Log "Native2WebForms sandbox run  $(Get-Date)"
Log "OS: $([Environment]::OSVersion.VersionString)"
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
Log ("dotnet on PATH: " + $(if ($dotnet) { 'YES (' + ((& dotnet --list-runtimes) -join '; ') + ')' } else { 'no' }))
$wv = Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}' -ErrorAction SilentlyContinue
Log ("WebView2 Runtime: " + $(if ($wv) { $wv.pv } else { 'NOT INSTALLED' }))

# work from the sandbox's own disk, not the mapped folder
$work = 'C:\Users\WDAGUtilityAccount\Desktop\n2wf'
New-Item -ItemType Directory -Force $work | Out-Null
foreach ($app in 'Hello', 'Playground', 'Conformance') {
    Copy-Item "C:\n2wf\apps\$app\release_win-x64\$app.exe" $work
    Log ("{0,-12} {1,6:N1} MB   other files next to it: {2}" -f "$app.exe", ((Get-Item "$work\$app.exe").Length / 1MB), (@(Get-ChildItem "C:\n2wf\apps\$app\release_win-x64" -File).Count - 1))
}

Log ''
Log 'Running the Conformance suite (a few dialogs flash by, that is normal)...'
$p = Start-Process "$work\Conformance.exe" -ArgumentList '--out', "$out\conformance.txt" -PassThru
if (-not $p.WaitForExit(300000)) { Stop-Process -Id $p.Id -Force; Log 'Conformance TIMED OUT after 5 minutes' }
else { Log ("Conformance exit code: " + $p.ExitCode) }
if (Test-Path "$out\conformance.txt") { Log ((Get-Content "$out\conformance.txt" | Where-Object { $_ -match '^(FAIL|DONE|WATCHDOG)' }) -join "`r`n") }

Log ''
Log 'Done. Opening Hello and Playground for you to click through.'
Start-Process "$work\Hello.exe"
Start-Process "$work\Playground.exe"
'@
Set-Content -Path (Join-Path $sandbox 'run.ps1') -Value $runScript -Encoding utf8

$wsb = @"
<Configuration>
  <VGpu>Disable</VGpu>
  <Networking>Enable</Networking>
  <MappedFolders>
    <MappedFolder><HostFolder>$publish</HostFolder><SandboxFolder>C:\n2wf\apps</SandboxFolder><ReadOnly>true</ReadOnly></MappedFolder>
    <MappedFolder><HostFolder>$sandbox</HostFolder><SandboxFolder>C:\n2wf\run</SandboxFolder><ReadOnly>true</ReadOnly></MappedFolder>
    <MappedFolder><HostFolder>$out</HostFolder><SandboxFolder>C:\n2wf\out</SandboxFolder><ReadOnly>false</ReadOnly></MappedFolder>
  </MappedFolders>
  <LogonCommand>
    <Command>powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\n2wf\run\run.ps1</Command>
  </LogonCommand>
</Configuration>
"@
Set-Content -Path (Join-Path $sandbox 'n2wf.wsb') -Value $wsb -Encoding utf8

Write-Host "Ready: $(Join-Path $sandbox 'n2wf.wsb')"
Write-Host "Double-click it. Results appear in $out (sandbox-report.txt, conformance.txt)."
