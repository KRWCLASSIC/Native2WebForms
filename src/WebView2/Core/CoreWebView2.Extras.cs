#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed partial class CoreWebView2
{
    // lazily created native subscriptions, so an unused event costs nothing
    private NativeEvent<CoreWebView2DownloadStartingEventArgs>? _downloadStarting;
    private NativeEvent<CoreWebView2FrameCreatedEventArgs>? _frameCreated;
    private NativeEvent<CoreWebView2NavigationStartingEventArgs>? _frameNavigationStarting;
    private NativeEvent<CoreWebView2NavigationCompletedEventArgs>? _frameNavigationCompleted;
    private NativeEvent<CoreWebView2ScriptDialogOpeningEventArgs>? _scriptDialogOpening;
    private NativeEvent<CoreWebView2PermissionRequestedEventArgs>? _permissionRequested;
    private NativeEvent<CoreWebView2ContextMenuRequestedEventArgs>? _contextMenuRequested;
    private NativeEvent<CoreWebView2BasicAuthenticationRequestedEventArgs>? _basicAuthenticationRequested;
    private NativeEvent<CoreWebView2WebResourceResponseReceivedEventArgs>? _webResourceResponseReceived;
    private NativeEvent<EventArgs>? _statusBarTextChanged, _faviconChanged, _isMutedChanged, _isDocumentPlayingAudioChanged;

    // ---- state ----
    public CoreWebView2CookieManager CookieManager => new(((ICoreWebView2_2)Native).get_CookieManager());
    public CoreWebView2Profile Profile => new(((ICoreWebView2_13)Native).get_Profile());
    public string StatusBarText => ((ICoreWebView2_12)Native).get_StatusBarText();
    public string FaviconUri => ((ICoreWebView2_15)Native).get_FaviconUri();
    public bool IsMuted { get => ((ICoreWebView2_8)Native).get_IsMuted(); set => ((ICoreWebView2_8)Native).put_IsMuted(value); }
    public bool IsDocumentPlayingAudio => ((ICoreWebView2_8)Native).get_IsDocumentPlayingAudio();
    public bool IsDefaultDownloadDialogOpen => ((ICoreWebView2_9)Native).get_IsDefaultDownloadDialogOpen();
    public CoreWebView2MemoryUsageTargetLevel MemoryUsageTargetLevel
    {
        get => ((ICoreWebView2_19)Native).get_MemoryUsageTargetLevel();
        set => ((ICoreWebView2_19)Native).put_MemoryUsageTargetLevel(value);
    }

    // ---- printing ----
    /// <summary>Renders the page to a PDF file. <paramref name="printSettings"/> may be null for defaults. Returns true on success.</summary>
    public Task<bool> PrintToPdfAsync(string resultFilePath, CoreWebView2PrintSettings? printSettings = null)
    {
        var tcs = Hr.NewTcs<bool>();
        ((ICoreWebView2_7)Native).PrintToPdf(resultFilePath, printSettings?.Native!, new PrintToPdfCompletedCallback((hr, ok) =>
            Hr.Complete(tcs, hr, "PrintToPdf failed", () => ok)));
        return tcs.Task;
    }

    /// <summary>Renders the page to PDF bytes in memory.</summary>
    public Task<Stream> PrintToPdfStreamAsync(CoreWebView2PrintSettings? printSettings = null)
    {
        var tcs = Hr.NewTcs<Stream>();
        ((ICoreWebView2_16)Native).PrintToPdfStream(printSettings?.Native!, new PrintToPdfStreamCompletedCallback((hr, stream) =>
            Hr.Complete<Stream>(tcs, hr, "PrintToPdfStream failed", () => new MemoryStream(ComStreamHelper.ReadAll(stream)))));
        return tcs.Task;
    }

    /// <summary>Prints straight to the printer named in <paramref name="printSettings"/> (no dialog).</summary>
    public Task<CoreWebView2PrintStatus> PrintAsync(CoreWebView2PrintSettings printSettings)
    {
        var tcs = Hr.NewTcs<CoreWebView2PrintStatus>();
        ((ICoreWebView2_16)Native).Print(printSettings.Native, new PrintCompletedCallback((hr, status) =>
            Hr.Complete(tcs, hr, "Print failed", () => status)));
        return tcs.Task;
    }

    /// <summary>Shows the browser print preview/dialog (or the system print dialog).</summary>
    public void ShowPrintUI(CoreWebView2PrintDialogKind printDialogKind = CoreWebView2PrintDialogKind.Browser) =>
        ((ICoreWebView2_16)Native).ShowPrintUI(printDialogKind);

    // ---- misc operations ----
    /// <summary>Captures the visible page as PNG or JPEG into <paramref name="imageStream"/>.</summary>
    public Task CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat imageFormat, Stream imageStream)
    {
        var tcs = Hr.NewTcs<bool>();
        var buffer = new MemoryComStream();
        Native.CapturePreview(imageFormat, buffer, new CapturePreviewCompletedCallback(hr =>
            Hr.Complete(tcs, hr, "CapturePreview failed", () =>
            {
                var bytes = buffer.ToArray();
                imageStream.Write(bytes, 0, bytes.Length);
                return true;
            })));
        return tcs.Task;
    }

    /// <summary>Suspends the page to save resources (it must be hidden). Returns true when suspended.</summary>
    public Task<bool> TrySuspendAsync()
    {
        var tcs = Hr.NewTcs<bool>();
        ((ICoreWebView2_3)Native).TrySuspend(new TrySuspendCompletedCallback((hr, ok) => Hr.Complete(tcs, hr, "TrySuspend failed", () => ok)));
        return tcs.Task;
    }

    public void Resume() => ((ICoreWebView2_3)Native).Resume();

    /// <summary>The favicon as an image stream in the requested format.</summary>
    public Task<Stream> GetFaviconAsync(CoreWebView2FaviconImageFormat format)
    {
        var tcs = Hr.NewTcs<Stream>();
        ((ICoreWebView2_15)Native).GetFavicon(format, new GetFaviconCompletedCallback((hr, stream) =>
            Hr.Complete<Stream>(tcs, hr, "GetFavicon failed", () => new MemoryStream(ComStreamHelper.ReadAll(stream)))));
        return tcs.Task;
    }

    public void NavigateWithWebResourceRequest(CoreWebView2WebResourceRequest request) =>
        ((ICoreWebView2_2)Native).NavigateWithWebResourceRequest(request.Native);

    public void OpenTaskManagerWindow() => ((ICoreWebView2_6)Native).OpenTaskManagerWindow();
    public void OpenDefaultDownloadDialog() => ((ICoreWebView2_9)Native).OpenDefaultDownloadDialog();
    public void CloseDefaultDownloadDialog() => ((ICoreWebView2_9)Native).CloseDefaultDownloadDialog();

    public Task<string> CallDevToolsProtocolMethodForSessionAsync(string sessionId, string methodName, string parametersAsJson)
    {
        var tcs = Hr.NewTcs<string>();
        ((ICoreWebView2_11)Native).CallDevToolsProtocolMethodForSession(sessionId, methodName, parametersAsJson,
            new CallDevToolsProtocolMethodCompletedCallback((hr, json) => Hr.Complete(tcs, hr, "CallDevToolsProtocolMethodForSession failed", () => json)));
        return tcs.Task;
    }

    public CoreWebView2DevToolsProtocolEventReceiver GetDevToolsProtocolEventReceiver(string eventName) =>
        new(Native.GetDevToolsProtocolEventReceiver(eventName));

    // ---- events ----
    public event EventHandler<CoreWebView2DownloadStartingEventArgs>? DownloadStarting
    {
        add => (_downloadStarting ??= new(this,
            raise => { ((ICoreWebView2_4)Native).add_DownloadStarting(new DownloadStartingEventCallback((_, a) => raise(new CoreWebView2DownloadStartingEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2_4)Native).remove_DownloadStarting(t))).Add(value);
        remove => _downloadStarting?.Remove(value);
    }

    public event EventHandler<CoreWebView2FrameCreatedEventArgs>? FrameCreated
    {
        add => (_frameCreated ??= new(this,
            raise => { ((ICoreWebView2_4)Native).add_FrameCreated(new FrameCreatedEventCallback((_, a) => raise(new CoreWebView2FrameCreatedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2_4)Native).remove_FrameCreated(t))).Add(value);
        remove => _frameCreated?.Remove(value);
    }

    public event EventHandler<CoreWebView2NavigationStartingEventArgs>? FrameNavigationStarting
    {
        add => (_frameNavigationStarting ??= new(this,
            raise => { Native.add_FrameNavigationStarting(new NavigationStartingEventCallback((_, a) => raise(new CoreWebView2NavigationStartingEventArgs(a))), out long t); return t; },
            t => Native.remove_FrameNavigationStarting(t))).Add(value);
        remove => _frameNavigationStarting?.Remove(value);
    }

    public event EventHandler<CoreWebView2NavigationCompletedEventArgs>? FrameNavigationCompleted
    {
        add => (_frameNavigationCompleted ??= new(this,
            raise => { Native.add_FrameNavigationCompleted(new NavigationCompletedEventCallback((_, a) => raise(new CoreWebView2NavigationCompletedEventArgs(a))), out long t); return t; },
            t => Native.remove_FrameNavigationCompleted(t))).Add(value);
        remove => _frameNavigationCompleted?.Remove(value);
    }

    public event EventHandler<CoreWebView2ScriptDialogOpeningEventArgs>? ScriptDialogOpening
    {
        add => (_scriptDialogOpening ??= new(this,
            raise => { Native.add_ScriptDialogOpening(new ScriptDialogOpeningEventCallback((_, a) => raise(new CoreWebView2ScriptDialogOpeningEventArgs(a))), out long t); return t; },
            t => Native.remove_ScriptDialogOpening(t))).Add(value);
        remove => _scriptDialogOpening?.Remove(value);
    }

    public event EventHandler<CoreWebView2PermissionRequestedEventArgs>? PermissionRequested
    {
        add => (_permissionRequested ??= new(this,
            raise => { Native.add_PermissionRequested(new PermissionRequestedEventCallback((_, a) => raise(new CoreWebView2PermissionRequestedEventArgs(a))), out long t); return t; },
            t => Native.remove_PermissionRequested(t))).Add(value);
        remove => _permissionRequested?.Remove(value);
    }

    public event EventHandler<CoreWebView2ContextMenuRequestedEventArgs>? ContextMenuRequested
    {
        add => (_contextMenuRequested ??= new(this,
            raise => { ((ICoreWebView2_11)Native).add_ContextMenuRequested(new ContextMenuRequestedEventCallback((_, a) => raise(new CoreWebView2ContextMenuRequestedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2_11)Native).remove_ContextMenuRequested(t))).Add(value);
        remove => _contextMenuRequested?.Remove(value);
    }

    public event EventHandler<CoreWebView2BasicAuthenticationRequestedEventArgs>? BasicAuthenticationRequested
    {
        add => (_basicAuthenticationRequested ??= new(this,
            raise => { ((ICoreWebView2_10)Native).add_BasicAuthenticationRequested(new BasicAuthenticationRequestedEventCallback((_, a) => raise(new CoreWebView2BasicAuthenticationRequestedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2_10)Native).remove_BasicAuthenticationRequested(t))).Add(value);
        remove => _basicAuthenticationRequested?.Remove(value);
    }

    public event EventHandler<CoreWebView2WebResourceResponseReceivedEventArgs>? WebResourceResponseReceived
    {
        add => (_webResourceResponseReceived ??= new(this,
            raise => { ((ICoreWebView2_2)Native).add_WebResourceResponseReceived(new WebResourceResponseReceivedEventCallback((_, a) => raise(new CoreWebView2WebResourceResponseReceivedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2_2)Native).remove_WebResourceResponseReceived(t))).Add(value);
        remove => _webResourceResponseReceived?.Remove(value);
    }

    public event EventHandler<EventArgs>? StatusBarTextChanged
    {
        add => (_statusBarTextChanged ??= new(this,
            raise => { ((ICoreWebView2_12)Native).add_StatusBarTextChanged(new StatusBarTextChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => ((ICoreWebView2_12)Native).remove_StatusBarTextChanged(t))).Add(value);
        remove => _statusBarTextChanged?.Remove(value);
    }

    public event EventHandler<EventArgs>? FaviconChanged
    {
        add => (_faviconChanged ??= new(this,
            raise => { ((ICoreWebView2_15)Native).add_FaviconChanged(new FaviconChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => ((ICoreWebView2_15)Native).remove_FaviconChanged(t))).Add(value);
        remove => _faviconChanged?.Remove(value);
    }

    public event EventHandler<EventArgs>? IsMutedChanged
    {
        add => (_isMutedChanged ??= new(this,
            raise => { ((ICoreWebView2_8)Native).add_IsMutedChanged(new IsMutedChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => ((ICoreWebView2_8)Native).remove_IsMutedChanged(t))).Add(value);
        remove => _isMutedChanged?.Remove(value);
    }

    public event EventHandler<EventArgs>? IsDocumentPlayingAudioChanged
    {
        add => (_isDocumentPlayingAudioChanged ??= new(this,
            raise => { ((ICoreWebView2_8)Native).add_IsDocumentPlayingAudioChanged(new IsDocumentPlayingAudioChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => ((ICoreWebView2_8)Native).remove_IsDocumentPlayingAudioChanged(t))).Add(value);
        remove => _isDocumentPlayingAudioChanged?.Remove(value);
    }
}
