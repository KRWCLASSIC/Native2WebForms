#nullable enable
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Native2WebForms.Interop;

/// <summary>
/// The three exports of the WebView2 loader. In a NativeAOT publish the library name "WebView2Loader" is bound
/// statically (see build/Native2WebForms.targets: DirectPInvoke + WebView2LoaderStatic.lib), so no DLL ships.
/// In a normal JIT build it resolves to WebView2Loader.dll next to the exe (the targets copy it there).
/// </summary>
public static partial class WebView2Native
{
    public const string LoaderName = "WebView2Loader";

    [LibraryImport(LoaderName, StringMarshalling = StringMarshalling.Utf16)]
    public static partial int CreateCoreWebView2EnvironmentWithOptions(
        string? browserExecutableFolder,
        string? userDataFolder,
        ICoreWebView2EnvironmentOptions? environmentOptions,
        ICoreWebView2CreateCoreWebView2EnvironmentCompletedHandler environmentCreatedHandler);

    [LibraryImport(LoaderName, StringMarshalling = StringMarshalling.Utf16)]
    public static partial int GetAvailableCoreWebView2BrowserVersionString(
        string? browserExecutableFolder,
        [MarshalAs(UnmanagedType.LPWStr)] out string versionInfo);

    [LibraryImport(LoaderName, StringMarshalling = StringMarshalling.Utf16)]
    public static partial int CompareBrowserVersions(
        string version1,
        string version2,
        out int result);
}
