#nullable enable
using System;
using System.Threading.Tasks;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

/// <summary>
/// NativeAOT-safe mirror of Microsoft.Web.WebView2.Core.CoreWebView2 (commonly used subset).
/// Members that cannot work without built-in COM (host objects) throw <see cref="NotSupportedException"/>.
/// </summary>
public sealed partial class CoreWebView2
{
    internal ICoreWebView2 Native { get; }
    private CoreWebView2Environment? _environment;
    private CoreWebView2Settings? _settings;

    private readonly NativeEvent<CoreWebView2NavigationStartingEventArgs> _navigationStarting;
    private readonly NativeEvent<CoreWebView2NavigationCompletedEventArgs> _navigationCompleted;
    private readonly NativeEvent<CoreWebView2SourceChangedEventArgs> _sourceChanged;
    private readonly NativeEvent<CoreWebView2ContentLoadingEventArgs> _contentLoading;
    private readonly NativeEvent<CoreWebView2DOMContentLoadedEventArgs> _domContentLoaded;
    private readonly NativeEvent<EventArgs> _historyChanged;
    private readonly NativeEvent<EventArgs> _documentTitleChanged;
    private readonly NativeEvent<EventArgs> _windowCloseRequested;
    private readonly NativeEvent<EventArgs> _containsFullScreenElementChanged;
    private readonly NativeEvent<CoreWebView2WebMessageReceivedEventArgs> _webMessageReceived;
    private readonly NativeEvent<CoreWebView2NewWindowRequestedEventArgs> _newWindowRequested;
    private readonly NativeEvent<CoreWebView2ProcessFailedEventArgs> _processFailed;
    private readonly NativeEvent<CoreWebView2WebResourceRequestedEventArgs> _webResourceRequested;

    internal CoreWebView2(ICoreWebView2 native, CoreWebView2Environment? environment = null)
    {
        Native = native;
        _environment = environment;

        _navigationStarting = new(this,
            raise => { Native.add_NavigationStarting(new NavigationStartingEventCallback((_, a) => raise(new CoreWebView2NavigationStartingEventArgs(a))), out long t); return t; },
            t => Native.remove_NavigationStarting(t));
        _navigationCompleted = new(this,
            raise => { Native.add_NavigationCompleted(new NavigationCompletedEventCallback((_, a) => raise(new CoreWebView2NavigationCompletedEventArgs(a))), out long t); return t; },
            t => Native.remove_NavigationCompleted(t));
        _sourceChanged = new(this,
            raise => { Native.add_SourceChanged(new SourceChangedEventCallback((_, a) => raise(new CoreWebView2SourceChangedEventArgs(a))), out long t); return t; },
            t => Native.remove_SourceChanged(t));
        _contentLoading = new(this,
            raise => { Native.add_ContentLoading(new ContentLoadingEventCallback((_, a) => raise(new CoreWebView2ContentLoadingEventArgs(a))), out long t); return t; },
            t => Native.remove_ContentLoading(t));
        _domContentLoaded = new(this,
            raise => { ((ICoreWebView2_2)Native).add_DOMContentLoaded(new DOMContentLoadedEventCallback((_, a) => raise(new CoreWebView2DOMContentLoadedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2_2)Native).remove_DOMContentLoaded(t));
        _historyChanged = new(this,
            raise => { Native.add_HistoryChanged(new HistoryChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => Native.remove_HistoryChanged(t));
        _documentTitleChanged = new(this,
            raise => { Native.add_DocumentTitleChanged(new DocumentTitleChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => Native.remove_DocumentTitleChanged(t));
        _windowCloseRequested = new(this,
            raise => { Native.add_WindowCloseRequested(new WindowCloseRequestedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => Native.remove_WindowCloseRequested(t));
        _containsFullScreenElementChanged = new(this,
            raise => { Native.add_ContainsFullScreenElementChanged(new ContainsFullScreenElementChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => Native.remove_ContainsFullScreenElementChanged(t));
        _webMessageReceived = new(this,
            raise => { Native.add_WebMessageReceived(new WebMessageReceivedEventCallback((_, a) => raise(new CoreWebView2WebMessageReceivedEventArgs(a))), out long t); return t; },
            t => Native.remove_WebMessageReceived(t));
        _newWindowRequested = new(this,
            raise => { Native.add_NewWindowRequested(new NewWindowRequestedEventCallback((_, a) => raise(new CoreWebView2NewWindowRequestedEventArgs(a))), out long t); return t; },
            t => Native.remove_NewWindowRequested(t));
        _processFailed = new(this,
            raise => { Native.add_ProcessFailed(new ProcessFailedEventCallback((_, a) => raise(new CoreWebView2ProcessFailedEventArgs(a))), out long t); return t; },
            t => Native.remove_ProcessFailed(t));
        _webResourceRequested = new(this,
            raise => { Native.add_WebResourceRequested(new WebResourceRequestedEventCallback((_, a) => raise(new CoreWebView2WebResourceRequestedEventArgs(a))), out long t); return t; },
            t => Native.remove_WebResourceRequested(t));
    }

    // ---- properties ----
    public CoreWebView2Settings Settings => _settings ??= new CoreWebView2Settings(Native.get_Settings());
    public string Source => Native.get_Source();
    public bool CanGoBack => Native.get_CanGoBack();
    public bool CanGoForward => Native.get_CanGoForward();
    public string DocumentTitle => Native.get_DocumentTitle();
    public uint BrowserProcessId => Native.get_BrowserProcessId();
    public bool ContainsFullScreenElement => Native.get_ContainsFullScreenElement();
    public bool IsSuspended => ((ICoreWebView2_3)Native).get_IsSuspended();

    public CoreWebView2Environment Environment =>
        _environment ??= new CoreWebView2Environment(((ICoreWebView2_2)Native).get_Environment());

    // ---- navigation ----
    public void Navigate(string uri) => Native.Navigate(uri);
    public void NavigateToString(string htmlContent) => Native.NavigateToString(htmlContent);
    public void Reload() => Native.Reload();
    public void Stop() => Native.Stop();
    public void GoBack() => Native.GoBack();
    public void GoForward() => Native.GoForward();

    // ---- scripting / messaging ----
    public Task<string> ExecuteScriptAsync(string javaScript)
    {
        var tcs = Hr.NewTcs<string>();
        Native.ExecuteScript(javaScript, new ExecuteScriptCompletedCallback((hr, json) =>
            Hr.Complete(tcs, hr, "ExecuteScript failed", () => json ?? "null")));
        return tcs.Task;
    }

    public Task<string> AddScriptToExecuteOnDocumentCreatedAsync(string javaScript)
    {
        var tcs = Hr.NewTcs<string>();
        Native.AddScriptToExecuteOnDocumentCreated(javaScript, new AddScriptToExecuteOnDocumentCreatedCompletedCallback((hr, id) =>
            Hr.Complete(tcs, hr, "AddScriptToExecuteOnDocumentCreated failed", () => id)));
        return tcs.Task;
    }

    public void RemoveScriptToExecuteOnDocumentCreated(string id) => Native.RemoveScriptToExecuteOnDocumentCreated(id);
    public void PostWebMessageAsJson(string webMessageAsJson) => Native.PostWebMessageAsJson(webMessageAsJson);
    public void PostWebMessageAsString(string webMessageAsString) => Native.PostWebMessageAsString(webMessageAsString);

    public Task<string> CallDevToolsProtocolMethodAsync(string methodName, string parametersAsJson)
    {
        var tcs = Hr.NewTcs<string>();
        Native.CallDevToolsProtocolMethod(methodName, parametersAsJson, new CallDevToolsProtocolMethodCompletedCallback((hr, json) =>
            Hr.Complete(tcs, hr, "CallDevToolsProtocolMethod failed", () => json)));
        return tcs.Task;
    }

    public void OpenDevToolsWindow() => Native.OpenDevToolsWindow();

    // ---- resources ----
    public void AddWebResourceRequestedFilter(string uri, CoreWebView2WebResourceContext resourceContext) =>
        Native.AddWebResourceRequestedFilter(uri, resourceContext);

    public void RemoveWebResourceRequestedFilter(string uri, CoreWebView2WebResourceContext resourceContext) =>
        Native.RemoveWebResourceRequestedFilter(uri, resourceContext);

    public void SetVirtualHostNameToFolderMapping(string hostName, string folderPath, CoreWebView2HostResourceAccessKind accessKind) =>
        ((ICoreWebView2_3)Native).SetVirtualHostNameToFolderMapping(hostName, folderPath, accessKind);

    public void ClearVirtualHostNameToFolderMapping(string hostName) =>
        ((ICoreWebView2_3)Native).ClearVirtualHostNameToFolderMapping(hostName);

    /// <summary>Host objects need IDispatch/VARIANT, which is built-in COM and unavailable under NativeAOT. Use web messages.</summary>
    public void AddHostObjectToScript(string name, object rawObject) =>
        throw new NotSupportedException("Host objects require built-in COM (IDispatch), which NativeAOT does not support. Use PostWebMessage*/WebMessageReceived instead.");

    public void RemoveHostObjectFromScript(string name) =>
        throw new NotSupportedException("Host objects are not supported under NativeAOT; see AddHostObjectToScript.");

    // ---- events ----
    public event EventHandler<CoreWebView2NavigationStartingEventArgs>? NavigationStarting { add => _navigationStarting.Add(value); remove => _navigationStarting.Remove(value); }
    public event EventHandler<CoreWebView2NavigationCompletedEventArgs>? NavigationCompleted { add => _navigationCompleted.Add(value); remove => _navigationCompleted.Remove(value); }
    public event EventHandler<CoreWebView2SourceChangedEventArgs>? SourceChanged { add => _sourceChanged.Add(value); remove => _sourceChanged.Remove(value); }
    public event EventHandler<CoreWebView2ContentLoadingEventArgs>? ContentLoading { add => _contentLoading.Add(value); remove => _contentLoading.Remove(value); }
    public event EventHandler<CoreWebView2DOMContentLoadedEventArgs>? DOMContentLoaded { add => _domContentLoaded.Add(value); remove => _domContentLoaded.Remove(value); }
    public event EventHandler<EventArgs>? HistoryChanged { add => _historyChanged.Add(value); remove => _historyChanged.Remove(value); }
    public event EventHandler<EventArgs>? DocumentTitleChanged { add => _documentTitleChanged.Add(value); remove => _documentTitleChanged.Remove(value); }
    public event EventHandler<EventArgs>? WindowCloseRequested { add => _windowCloseRequested.Add(value); remove => _windowCloseRequested.Remove(value); }
    public event EventHandler<EventArgs>? ContainsFullScreenElementChanged { add => _containsFullScreenElementChanged.Add(value); remove => _containsFullScreenElementChanged.Remove(value); }
    public event EventHandler<CoreWebView2WebMessageReceivedEventArgs>? WebMessageReceived { add => _webMessageReceived.Add(value); remove => _webMessageReceived.Remove(value); }
    public event EventHandler<CoreWebView2NewWindowRequestedEventArgs>? NewWindowRequested { add => _newWindowRequested.Add(value); remove => _newWindowRequested.Remove(value); }
    public event EventHandler<CoreWebView2ProcessFailedEventArgs>? ProcessFailed { add => _processFailed.Add(value); remove => _processFailed.Remove(value); }
    public event EventHandler<CoreWebView2WebResourceRequestedEventArgs>? WebResourceRequested { add => _webResourceRequested.Add(value); remove => _webResourceRequested.Remove(value); }
}
