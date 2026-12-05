#nullable enable
using System;
using System.Threading.Tasks;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

/// <summary>An iframe inside the page.</summary>
public sealed class CoreWebView2Frame
{
    private readonly ICoreWebView2Frame _n;
    private NativeEvent<EventArgs>? _nameChanged, _destroyed;
    private NativeEvent<CoreWebView2NavigationStartingEventArgs>? _navigationStarting;
    private NativeEvent<CoreWebView2NavigationCompletedEventArgs>? _navigationCompleted;
    private NativeEvent<CoreWebView2ContentLoadingEventArgs>? _contentLoading;
    private NativeEvent<CoreWebView2DOMContentLoadedEventArgs>? _domContentLoaded;
    private NativeEvent<CoreWebView2WebMessageReceivedEventArgs>? _webMessageReceived;

    internal CoreWebView2Frame(ICoreWebView2Frame n) => _n = n;

    public string Name => _n.get_Name();
    public bool IsDestroyed() => _n.IsDestroyed();

    public Task<string> ExecuteScriptAsync(string javaScript)
    {
        var tcs = Hr.NewTcs<string>();
        ((ICoreWebView2Frame2)_n).ExecuteScript(javaScript, new ExecuteScriptCompletedCallback((hr, json) =>
            Hr.Complete(tcs, hr, "Frame ExecuteScript failed", () => json ?? "null")));
        return tcs.Task;
    }

    public void PostWebMessageAsJson(string webMessageAsJson) => ((ICoreWebView2Frame2)_n).PostWebMessageAsJson(webMessageAsJson);
    public void PostWebMessageAsString(string webMessageAsString) => ((ICoreWebView2Frame2)_n).PostWebMessageAsString(webMessageAsString);

    public event EventHandler<EventArgs>? NameChanged
    {
        add => (_nameChanged ??= new(this,
            raise => { _n.add_NameChanged(new FrameNameChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_NameChanged(t))).Add(value);
        remove => _nameChanged?.Remove(value);
    }

    public event EventHandler<EventArgs>? Destroyed
    {
        add => (_destroyed ??= new(this,
            raise => { _n.add_Destroyed(new FrameDestroyedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_Destroyed(t))).Add(value);
        remove => _destroyed?.Remove(value);
    }

    public event EventHandler<CoreWebView2NavigationStartingEventArgs>? NavigationStarting
    {
        add => (_navigationStarting ??= new(this,
            raise => { ((ICoreWebView2Frame2)_n).add_NavigationStarting(new FrameNavigationStartingEventCallback((_, a) => raise(new CoreWebView2NavigationStartingEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2Frame2)_n).remove_NavigationStarting(t))).Add(value);
        remove => _navigationStarting?.Remove(value);
    }

    public event EventHandler<CoreWebView2NavigationCompletedEventArgs>? NavigationCompleted
    {
        add => (_navigationCompleted ??= new(this,
            raise => { ((ICoreWebView2Frame2)_n).add_NavigationCompleted(new FrameNavigationCompletedEventCallback((_, a) => raise(new CoreWebView2NavigationCompletedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2Frame2)_n).remove_NavigationCompleted(t))).Add(value);
        remove => _navigationCompleted?.Remove(value);
    }

    public event EventHandler<CoreWebView2ContentLoadingEventArgs>? ContentLoading
    {
        add => (_contentLoading ??= new(this,
            raise => { ((ICoreWebView2Frame2)_n).add_ContentLoading(new FrameContentLoadingEventCallback((_, a) => raise(new CoreWebView2ContentLoadingEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2Frame2)_n).remove_ContentLoading(t))).Add(value);
        remove => _contentLoading?.Remove(value);
    }

    public event EventHandler<CoreWebView2DOMContentLoadedEventArgs>? DOMContentLoaded
    {
        add => (_domContentLoaded ??= new(this,
            raise => { ((ICoreWebView2Frame2)_n).add_DOMContentLoaded(new FrameDOMContentLoadedEventCallback((_, a) => raise(new CoreWebView2DOMContentLoadedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2Frame2)_n).remove_DOMContentLoaded(t))).Add(value);
        remove => _domContentLoaded?.Remove(value);
    }

    public event EventHandler<CoreWebView2WebMessageReceivedEventArgs>? WebMessageReceived
    {
        add => (_webMessageReceived ??= new(this,
            raise => { ((ICoreWebView2Frame2)_n).add_WebMessageReceived(new FrameWebMessageReceivedEventCallback((_, a) => raise(new CoreWebView2WebMessageReceivedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2Frame2)_n).remove_WebMessageReceived(t))).Add(value);
        remove => _webMessageReceived?.Remove(value);
    }
}

public sealed class CoreWebView2FrameCreatedEventArgs : EventArgs
{
    private readonly ICoreWebView2FrameCreatedEventArgs _n;
    internal CoreWebView2FrameCreatedEventArgs(ICoreWebView2FrameCreatedEventArgs n) => _n = n;

    public CoreWebView2Frame Frame => new(_n.get_Frame());
}

/// <summary>The browser profile (cookies, cache, permissions, history) a WebView uses.</summary>
public sealed class CoreWebView2Profile
{
    private readonly ICoreWebView2Profile _n;
    internal CoreWebView2Profile(ICoreWebView2Profile n) => _n = n;

    public string ProfileName => _n.get_ProfileName();
    public bool IsInPrivateModeEnabled => _n.get_IsInPrivateModeEnabled();
    public string ProfilePath => _n.get_ProfilePath();
    public string DefaultDownloadFolderPath { get => _n.get_DefaultDownloadFolderPath(); set => _n.put_DefaultDownloadFolderPath(value); }
    public CoreWebView2PreferredColorScheme PreferredColorScheme { get => _n.get_PreferredColorScheme(); set => _n.put_PreferredColorScheme(value); }

    public CoreWebView2TrackingPreventionLevel PreferredTrackingPreventionLevel
    {
        get => ((ICoreWebView2Profile3)_n).get_PreferredTrackingPreventionLevel();
        set => ((ICoreWebView2Profile3)_n).put_PreferredTrackingPreventionLevel(value);
    }

    public CoreWebView2CookieManager CookieManager => new(((ICoreWebView2Profile5)_n).get_CookieManager());

    /// <summary>Clears the given kinds of browsing data (cache, cookies, history...).</summary>
    public Task ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds dataKinds)
    {
        var tcs = Hr.NewTcs<bool>();
        ((ICoreWebView2Profile2)_n).ClearBrowsingData(dataKinds, new ClearBrowsingDataCompletedCallback(hr =>
            Hr.Complete(tcs, hr, "ClearBrowsingData failed", () => true)));
        return tcs.Task;
    }

    public Task ClearBrowsingDataAsync()
    {
        var tcs = Hr.NewTcs<bool>();
        ((ICoreWebView2Profile2)_n).ClearBrowsingDataAll(new ClearBrowsingDataCompletedCallback(hr =>
            Hr.Complete(tcs, hr, "ClearBrowsingDataAll failed", () => true)));
        return tcs.Task;
    }
}

/// <summary>Per-WebView options chosen at creation time: which profile, and private (incognito) mode.</summary>
public sealed class CoreWebView2ControllerOptions
{
    internal ICoreWebView2ControllerOptions Native { get; }
    internal CoreWebView2ControllerOptions(ICoreWebView2ControllerOptions n) => Native = n;

    public string ProfileName { get => Native.get_ProfileName(); set => Native.put_ProfileName(value); }
    public bool IsInPrivateModeEnabled { get => Native.get_IsInPrivateModeEnabled(); set => Native.put_IsInPrivateModeEnabled(value); }
}

/// <summary>What the WinForms WebView2 control needs to create its environment and controller (mirrors the Microsoft class).</summary>
public sealed class CoreWebView2CreationProperties
{
    public string? BrowserExecutableFolder { get; set; }
    /// <summary>Profile folder. Null uses the build-time default (see Native2WebFormsUserData).</summary>
    public string? UserDataFolder { get; set; }
    public string? Language { get; set; }
    public string? ProfileName { get; set; }
    public bool IsInPrivateModeEnabled { get; set; }

    public Task<CoreWebView2Environment> CreateEnvironmentAsync()
    {
        var options = Language == null ? null : new CoreWebView2EnvironmentOptions { Language = Language };
        return CoreWebView2Environment.CreateAsync(BrowserExecutableFolder, UserDataFolder, options);
    }

    internal bool HasControllerOptions => !string.IsNullOrEmpty(ProfileName) || IsInPrivateModeEnabled;
}
