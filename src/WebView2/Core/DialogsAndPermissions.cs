#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

/// <summary>JavaScript alert / confirm / prompt / beforeunload. Set <c>Settings.AreDefaultScriptDialogsEnabled = false</c> to handle them yourself.</summary>
public sealed class CoreWebView2ScriptDialogOpeningEventArgs : EventArgs
{
    private readonly ICoreWebView2ScriptDialogOpeningEventArgs _n;
    internal CoreWebView2ScriptDialogOpeningEventArgs(ICoreWebView2ScriptDialogOpeningEventArgs n) => _n = n;

    public string Uri => _n.get_Uri();
    public CoreWebView2ScriptDialogKind Kind => _n.get_Kind();
    public string Message => _n.get_Message();
    public string DefaultText => _n.get_DefaultText();
    public string ResultText { get => _n.get_ResultText(); set => _n.put_ResultText(value); }
    /// <summary>Answer OK / Yes. Without calling this the dialog counts as dismissed.</summary>
    public void Accept() => _n.Accept();
    public CoreWebView2Deferral GetDeferral() => new(_n.GetDeferral());
}

public sealed class CoreWebView2PermissionRequestedEventArgs : EventArgs
{
    private readonly ICoreWebView2PermissionRequestedEventArgs _n;
    internal CoreWebView2PermissionRequestedEventArgs(ICoreWebView2PermissionRequestedEventArgs n) => _n = n;

    public string Uri => _n.get_Uri();
    public CoreWebView2PermissionKind PermissionKind => _n.get_PermissionKind();
    public bool IsUserInitiated => _n.get_IsUserInitiated();
    /// <summary>Allow, Deny or Default (ask the user).</summary>
    public CoreWebView2PermissionState State { get => _n.get_State(); set => _n.put_State(value); }
    public CoreWebView2Deferral GetDeferral() => new(_n.GetDeferral());
}

public sealed class CoreWebView2BasicAuthenticationResponse
{
    private readonly ICoreWebView2BasicAuthenticationResponse _n;
    internal CoreWebView2BasicAuthenticationResponse(ICoreWebView2BasicAuthenticationResponse n) => _n = n;

    public string UserName { get => _n.get_UserName(); set => _n.put_UserName(value); }
    public string Password { get => _n.get_Password(); set => _n.put_Password(value); }
}

public sealed class CoreWebView2BasicAuthenticationRequestedEventArgs : EventArgs
{
    private readonly ICoreWebView2BasicAuthenticationRequestedEventArgs _n;
    internal CoreWebView2BasicAuthenticationRequestedEventArgs(ICoreWebView2BasicAuthenticationRequestedEventArgs n) => _n = n;

    public string Uri => _n.get_Uri();
    public string Challenge => _n.get_Challenge();
    public CoreWebView2BasicAuthenticationResponse Response => new(_n.get_Response());
    /// <summary>True to cancel the request instead of answering it.</summary>
    public bool Cancel { get => _n.get_Cancel(); set => _n.put_Cancel(value); }
    public CoreWebView2Deferral GetDeferral() => new(_n.GetDeferral());
}

public sealed class CoreWebView2WebResourceResponseView
{
    private readonly ICoreWebView2WebResourceResponseView _n;
    internal CoreWebView2WebResourceResponseView(ICoreWebView2WebResourceResponseView n) => _n = n;

    public int StatusCode => _n.get_StatusCode();
    public string ReasonPhrase => _n.get_ReasonPhrase();
    public CoreWebView2HttpResponseHeaders Headers => new(_n.get_Headers());

    /// <summary>The response body (copied out of the native stream).</summary>
    public Task<Stream> GetContentAsync()
    {
        var tcs = Hr.NewTcs<Stream>();
        _n.GetContent(new WebResourceResponseViewGetContentCompletedCallback((hr, stream) =>
            Hr.Complete<Stream>(tcs, hr, "GetContent failed", () => new MemoryStream(ComStreamHelper.ReadAll(stream)))));
        return tcs.Task;
    }
}

public sealed class CoreWebView2WebResourceResponseReceivedEventArgs : EventArgs
{
    private readonly ICoreWebView2WebResourceResponseReceivedEventArgs _n;
    internal CoreWebView2WebResourceResponseReceivedEventArgs(ICoreWebView2WebResourceResponseReceivedEventArgs n) => _n = n;

    public CoreWebView2WebResourceRequest Request => new(_n.get_Request());
    public CoreWebView2WebResourceResponseView Response => new(_n.get_Response());
}

public sealed class CoreWebView2DevToolsProtocolEventReceivedEventArgs : EventArgs
{
    private readonly ICoreWebView2DevToolsProtocolEventReceivedEventArgs _n;
    internal CoreWebView2DevToolsProtocolEventReceivedEventArgs(ICoreWebView2DevToolsProtocolEventReceivedEventArgs n) => _n = n;

    public string ParameterObjectAsJson => _n.get_ParameterObjectAsJson();
}

/// <summary>Subscribe to one Chrome DevTools Protocol event (for example "Page.loadEventFired").</summary>
public sealed class CoreWebView2DevToolsProtocolEventReceiver
{
    private readonly ICoreWebView2DevToolsProtocolEventReceiver _n;
    private NativeEvent<CoreWebView2DevToolsProtocolEventReceivedEventArgs>? _received;
    internal CoreWebView2DevToolsProtocolEventReceiver(ICoreWebView2DevToolsProtocolEventReceiver n) => _n = n;

    public event EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs>? DevToolsProtocolEventReceived
    {
        add => (_received ??= new(this,
            raise => { _n.add_DevToolsProtocolEventReceived(new DevToolsProtocolEventReceivedEventCallback((_, a) => raise(new CoreWebView2DevToolsProtocolEventReceivedEventArgs(a))), out long t); return t; },
            t => _n.remove_DevToolsProtocolEventReceived(t))).Add(value);
        remove => _received?.Remove(value);
    }
}
