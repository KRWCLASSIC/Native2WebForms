#nullable enable
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Threading.Tasks;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

/// <summary>Managed mirror of Microsoft.Web.WebView2.Core.CoreWebView2EnvironmentOptions (the commonly used subset).</summary>
public class CoreWebView2EnvironmentOptions
{
    public CoreWebView2EnvironmentOptions() { }

    public CoreWebView2EnvironmentOptions(string? additionalBrowserArguments, string? language = null,
        string? targetCompatibleBrowserVersion = null, bool allowSingleSignOnUsingOSPrimaryAccount = false)
    {
        AdditionalBrowserArguments = additionalBrowserArguments;
        Language = language;
        if (targetCompatibleBrowserVersion != null) TargetCompatibleBrowserVersion = targetCompatibleBrowserVersion;
        AllowSingleSignOnUsingOSPrimaryAccount = allowSingleSignOnUsingOSPrimaryAccount;
    }

    public string? AdditionalBrowserArguments { get; set; }
    public string? Language { get; set; }
    /// <summary>Defaults to the browser version this binding was generated against (WebView2 SDK 1.0.3719.77).</summary>
    public string TargetCompatibleBrowserVersion { get; set; } = "144.0.3719.77";
    public bool AllowSingleSignOnUsingOSPrimaryAccount { get; set; }
    /// <summary>Fail environment creation if another process already uses the same user data folder with different options.</summary>
    public bool ExclusiveUserDataFolderAccess { get; set; }
    public bool IsCustomCrashReportingEnabled { get; set; }
    /// <summary>Edge tracking prevention. On by default, as in the Microsoft SDK.</summary>
    public bool EnableTrackingPrevention { get; set; } = true;
    public bool AreBrowserExtensionsEnabled { get; set; }
    public CoreWebView2ScrollbarStyle ScrollBarStyle { get; set; }
}

/// <summary>Native COM object handed to the WebView2 loader. The loader only calls the getters.</summary>
[GeneratedComClass]
internal sealed partial class EnvironmentOptionsNative :
    ICoreWebView2EnvironmentOptions, ICoreWebView2EnvironmentOptions2, ICoreWebView2EnvironmentOptions3,
    ICoreWebView2EnvironmentOptions5, ICoreWebView2EnvironmentOptions6, ICoreWebView2EnvironmentOptions8
{
    private readonly CoreWebView2EnvironmentOptions _o;
    public EnvironmentOptionsNative(CoreWebView2EnvironmentOptions o) => _o = o;

    public string get_AdditionalBrowserArguments() => _o.AdditionalBrowserArguments!;
    public void put_AdditionalBrowserArguments(string value) => _o.AdditionalBrowserArguments = value;
    public string get_Language() => _o.Language!;
    public void put_Language(string value) => _o.Language = value;
    public string get_TargetCompatibleBrowserVersion() => _o.TargetCompatibleBrowserVersion;
    public void put_TargetCompatibleBrowserVersion(string value) => _o.TargetCompatibleBrowserVersion = value;
    public bool get_AllowSingleSignOnUsingOSPrimaryAccount() => _o.AllowSingleSignOnUsingOSPrimaryAccount;
    public void put_AllowSingleSignOnUsingOSPrimaryAccount(bool allow) => _o.AllowSingleSignOnUsingOSPrimaryAccount = allow;

    public bool get_ExclusiveUserDataFolderAccess() => _o.ExclusiveUserDataFolderAccess;
    public void put_ExclusiveUserDataFolderAccess(bool value) => _o.ExclusiveUserDataFolderAccess = value;
    public bool get_IsCustomCrashReportingEnabled() => _o.IsCustomCrashReportingEnabled;
    public void put_IsCustomCrashReportingEnabled(bool value) => _o.IsCustomCrashReportingEnabled = value;
    public bool get_EnableTrackingPrevention() => _o.EnableTrackingPrevention;
    public void put_EnableTrackingPrevention(bool value) => _o.EnableTrackingPrevention = value;
    public bool get_AreBrowserExtensionsEnabled() => _o.AreBrowserExtensionsEnabled;
    public void put_AreBrowserExtensionsEnabled(bool value) => _o.AreBrowserExtensionsEnabled = value;
    public CoreWebView2ScrollbarStyle get_ScrollBarStyle() => _o.ScrollBarStyle;
    public void put_ScrollBarStyle(CoreWebView2ScrollbarStyle value) => _o.ScrollBarStyle = value;
}

public sealed partial class CoreWebView2Environment
{
    internal ICoreWebView2Environment Native { get; }
    internal CoreWebView2Environment(ICoreWebView2Environment n) => Native = n;

    /// <summary>
    /// Creates a WebView2 environment. <paramref name="browserExecutableFolder"/> null = installed Evergreen runtime.
    /// Fails with the loader's HRESULT when no WebView2 runtime is installed (no silent fallback).
    /// </summary>
    public static Task<CoreWebView2Environment> CreateAsync(
        string? browserExecutableFolder = null,
        string? userDataFolder = null,
        CoreWebView2EnvironmentOptions? options = null)
    {
        if (System.Threading.Thread.CurrentThread.GetApartmentState() != System.Threading.ApartmentState.STA)
            throw new InvalidOperationException(
                "WebView2 must be created on a single-threaded-apartment (STA) thread. Put [STAThread] on your Main method " +
                "(top-level statements cannot have it: use a normal Program class with a Main method).");

        // No explicit folder: use the developer's build-time choice (Native2WebFormsUserData, default LocalAppData).
        userDataFolder ??= Native2WebForms.Native2WebFormsConfig.ResolveUserDataFolder();

        var tcs = Hr.NewTcs<CoreWebView2Environment>();
        var handler = new CreateCoreWebView2EnvironmentCompletedCallback((hr, env) =>
            Hr.Complete(tcs, hr, "CreateCoreWebView2Environment failed", () => new CoreWebView2Environment(env)));

        ICoreWebView2EnvironmentOptions? nativeOptions = options == null ? null : new EnvironmentOptionsNative(options);
        int result = WebView2Native.CreateCoreWebView2EnvironmentWithOptions(
            browserExecutableFolder, userDataFolder, nativeOptions, handler);
        Hr.Check(result);
        return tcs.Task;
    }

    /// <summary>Installed runtime version, or null when none is installed.</summary>
    public static string? GetAvailableBrowserVersionString(string? browserExecutableFolder = null)
    {
        int hr = WebView2Native.GetAvailableCoreWebView2BrowserVersionString(browserExecutableFolder, out string version);
        return hr < 0 ? null : version;
    }

    public static int CompareBrowserVersions(string version1, string version2)
    {
        Hr.Check(WebView2Native.CompareBrowserVersions(version1, version2, out int result));
        return result;
    }

    public string BrowserVersionString => Native.get_BrowserVersionString();

    public Task<CoreWebView2Controller> CreateCoreWebView2ControllerAsync(IntPtr parentWindow)
    {
        var tcs = Hr.NewTcs<CoreWebView2Controller>();
        var handler = new CreateCoreWebView2ControllerCompletedCallback((hr, controller) =>
            Hr.Complete(tcs, hr, "CreateCoreWebView2Controller failed", () => new CoreWebView2Controller(controller, this)));
        Native.CreateCoreWebView2Controller(parentWindow, handler);
        return tcs.Task;
    }

    /// <summary>Builds a response for <see cref="CoreWebView2WebResourceRequestedEventArgs.Response"/> (bytes are copied).</summary>
    public CoreWebView2WebResourceResponse CreateWebResourceResponse(Stream? content, int statusCode, string reasonPhrase, string headers)
    {
        IStream? stream = null;
        if (content != null)
        {
            using var ms = new MemoryStream();
            content.CopyTo(ms);
            stream = new MemoryComStream(ms.ToArray());
        }
        return new CoreWebView2WebResourceResponse(Native.CreateWebResourceResponse(stream!, statusCode, reasonPhrase, headers));
    }
}
