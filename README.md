# Native2WebForms `0.1.0`

WebView2 and WinForms for NativeAOT. Write a normal WinForms app, publish a single exe.

Same `Microsoft.Web.WebView2` namespaces and type names, so existing code compiles unchanged. WebView2 is bound with source-generated COM, the loader is linked into the exe, and a few build files make `System.Windows.Forms` work under NativeAOT.

## Quick start

Add to your `.csproj`:

```xml
<Import Project="..\Native2WebForms\build\Native2WebForms.props" />

<ItemGroup>
  <ProjectReference Include="..\Native2WebForms\Native2WebForms.csproj" />
</ItemGroup>
```

Or as a NuGet package. Here `PublishAot` has to be in your own `.csproj`, because the very first restore needs it to fetch the NativeAOT compiler:

```xml
<PropertyGroup>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <PublishAot>true</PublishAot>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="Native2WebForms" Version="0.1.0" />
</ItemGroup>
```

Then use `Microsoft.Web.WebView2.WinForms.WebView2` like always (your `Main` needs `[STAThread]`, as in any WinForms app) and publish:

```text
dotnet publish -c Release -r win-x64
```

You get one exe. No DLLs, no folders. The only thing outside it is the WebView2 Runtime, which Windows 10/11 already has.

## Requirements

- Windows 10/11 x64
- .NET SDK 10.0.403 or newer (older ones ship a NativeAOT compiler with a Brotli decoder bug)
- Visual Studio "Desktop development with C++" workload (NativeAOT needs its linker)
- Internet on the first build: the WebView2 loader package is downloaded to `%TEMP%\Native2WebForms\deps` (SHA-512 checked) and reused after that

## Features

- WebView2: navigation, scripts, web messages, DevTools, serving your UI from inside the exe, cookies, downloads, print to PDF, screenshots, context menus, script dialogs, permissions, frames, profiles and private mode
- WinForms under NativeAOT: controls, dialogs, printing, clipboard, drag and drop, MDI, data binding, designer forms, user settings
- Per-monitor DPI awareness by default
- Normal F5 debug builds work too (the loader DLL is copied next to the exe, publishes never get it)

## Build properties

Set them in your `.csproj`, all optional.

| Property | Default | What it does |
| :--- | :--- | :--- |
| `Native2WebFormsProfile` | `Full` | `Lean` keeps only the core (about 19 MB exe), `Full` adds binding, designer forms, settings, MDI (about 36 MB) |
| `Native2WebFormsUserData` | `LocalAppData` | Where WebView2 keeps its profile: `LocalAppData`, `BesideExe` or `Temp` (wiped on exit) |
| `Native2WebFormsCopyLoader` | `true` | Copy `WebView2Loader.dll` into normal (F5) build output |
| `Native2WebFormsSettings` | per profile | Keep `ApplicationSettingsBase` working (+3 MB) |
| `Native2WebFormsDesignerSupport` | per profile | Keep designer resource loading working (+5 MB) |
| `Native2WebFormsDataGridView` | per profile | Keep `DataGridView` cells and columns working |
| `Native2WebFormsRootApp` | `true` | Keep your own types visible to reflection (binding, settings) |
| `Native2WebFormsDepsDir` | `%TEMP%\Native2WebForms\deps\` | Where the downloaded WebView2 loader lives |
| `ApplicationHighDpiMode` | `PerMonitorV2` | Standard WinForms setting, just defaulted |

## Known issues

- `PrintDialog` with `UseEXDialog = true` opens a blank window and hangs. The default (`false`) works.
- Not possible under NativeAOT: ActiveX, the old IE `WebBrowser`, COM automation, `AddHostObjectToScript` (use web messages), `Reflection.Emit`.
- Forms built in code do not re-scale when dragged between monitors with different scaling unless you set `AutoScaleMode = AutoScaleMode.Dpi` (and `AutoScaleDimensions = new SizeF(96, 96)`).
- Only x64 is tested. x86 and arm64 should link but nobody has run them.

## Project tree

```text
Native2WebForms.csproj      # The library
Directory.Build.props       # Centralized output in .temp/artifacts
build/                      # Imported by apps: props, targets, .rd.xml reflection directives
src/
│   ├── Interop/            # COM bindings (Generated/ comes from WebView2.idl), IStream, loader P/Invoke
│   ├── WebView2/Core/      # Microsoft.Web.WebView2.Core mirror
│   ├── WebView2/WinForms/  # Microsoft.Web.WebView2.WinForms mirror
│   └── Config/             # Native2WebFormsConfig (user data folder)
scripts/                    # gen_bindings.py (IDL -> C#), gen_designer_rd.ps1, sandbox-test.ps1 (clean-Windows test)
examples/                   # Hello (smallest app), Playground (click-through test bench)
tests/Conformance/          # Self-running test suite, publish it and run it
.temp/                      # Build output and downloaded dependencies (gitignored)
```

## Building

```text
dotnet publish examples/Hello -c Release
tests/Conformance: dotnet publish -c Release, then run Conformance.exe --out results.txt
```

Regenerating the COM bindings needs Python and `WebView2.idl` from the `Microsoft.Web.WebView2` package:

```text
python scripts/gen_bindings.py <path>/WebView2.idl src/Interop/Generated --all
```

## License

MIT, see [LICENSE](./LICENSE). The WebView2 loader is Microsoft's, see [THIRD-PARTY-NOTICES.txt](./THIRD-PARTY-NOTICES.txt).
