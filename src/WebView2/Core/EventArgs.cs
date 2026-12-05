#nullable enable
using System;
using System.IO;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed class CoreWebView2NavigationStartingEventArgs : EventArgs
{
    private readonly ICoreWebView2NavigationStartingEventArgs _n;
    internal CoreWebView2NavigationStartingEventArgs(ICoreWebView2NavigationStartingEventArgs n) => _n = n;

    public string Uri => _n.get_Uri();
    public bool IsUserInitiated => _n.get_IsUserInitiated();
    public bool IsRedirected => _n.get_IsRedirected();
    public bool Cancel { get => _n.get_Cancel(); set => _n.put_Cancel(value); }
    public ulong NavigationId => _n.get_NavigationId();
}

public sealed class CoreWebView2NavigationCompletedEventArgs : EventArgs
{
    private readonly ICoreWebView2NavigationCompletedEventArgs _n;
    internal CoreWebView2NavigationCompletedEventArgs(ICoreWebView2NavigationCompletedEventArgs n) => _n = n;

    public bool IsSuccess => _n.get_IsSuccess();
    public CoreWebView2WebErrorStatus WebErrorStatus => _n.get_WebErrorStatus();
    public ulong NavigationId => _n.get_NavigationId();
}

public sealed class CoreWebView2SourceChangedEventArgs : EventArgs
{
    private readonly ICoreWebView2SourceChangedEventArgs _n;
    internal CoreWebView2SourceChangedEventArgs(ICoreWebView2SourceChangedEventArgs n) => _n = n;

    public bool IsNewDocument => _n.get_IsNewDocument();
}

public sealed class CoreWebView2ContentLoadingEventArgs : EventArgs
{
    private readonly ICoreWebView2ContentLoadingEventArgs _n;
    internal CoreWebView2ContentLoadingEventArgs(ICoreWebView2ContentLoadingEventArgs n) => _n = n;

    public bool IsErrorPage => _n.get_IsErrorPage();
    public ulong NavigationId => _n.get_NavigationId();
}

public sealed class CoreWebView2DOMContentLoadedEventArgs : EventArgs
{
    private readonly ICoreWebView2DOMContentLoadedEventArgs _n;
    internal CoreWebView2DOMContentLoadedEventArgs(ICoreWebView2DOMContentLoadedEventArgs n) => _n = n;

    public ulong NavigationId => _n.get_NavigationId();
}

public sealed class CoreWebView2WebMessageReceivedEventArgs : EventArgs
{
    private readonly ICoreWebView2WebMessageReceivedEventArgs _n;
    internal CoreWebView2WebMessageReceivedEventArgs(ICoreWebView2WebMessageReceivedEventArgs n) => _n = n;

    public string Source => _n.get_Source();
    public string WebMessageAsJson => _n.get_WebMessageAsJson();
    /// <summary>Throws if the posted message is not a string (same as the Microsoft API).</summary>
    public string TryGetWebMessageAsString() => _n.TryGetWebMessageAsString();
}

public sealed class CoreWebView2ProcessFailedEventArgs : EventArgs
{
    private readonly ICoreWebView2ProcessFailedEventArgs _n;
    internal CoreWebView2ProcessFailedEventArgs(ICoreWebView2ProcessFailedEventArgs n) => _n = n;

    public CoreWebView2ProcessFailedKind ProcessFailedKind => _n.get_ProcessFailedKind();
}

public sealed class CoreWebView2Deferral
{
    private readonly ICoreWebView2Deferral _n;
    internal CoreWebView2Deferral(ICoreWebView2Deferral n) => _n = n;

    public void Complete() => _n.Complete();
}

public sealed class CoreWebView2NewWindowRequestedEventArgs : EventArgs
{
    private readonly ICoreWebView2NewWindowRequestedEventArgs _n;
    internal CoreWebView2NewWindowRequestedEventArgs(ICoreWebView2NewWindowRequestedEventArgs n) => _n = n;

    public string Uri => _n.get_Uri();
    public bool IsUserInitiated => _n.get_IsUserInitiated();
    public bool Handled { get => _n.get_Handled(); set => _n.put_Handled(value); }

    public CoreWebView2? NewWindow
    {
        get { var w = _n.get_NewWindow(); return w == null ? null : new CoreWebView2(w); }
        set => _n.put_NewWindow(value?.Native!);
    }

    public CoreWebView2Deferral GetDeferral() => new(_n.GetDeferral());
}

public sealed class CoreWebView2HttpRequestHeaders
{
    private readonly ICoreWebView2HttpRequestHeaders _n;
    internal CoreWebView2HttpRequestHeaders(ICoreWebView2HttpRequestHeaders n) => _n = n;

    public string GetHeader(string name) => _n.GetHeader(name);
    public bool Contains(string name) => _n.Contains(name);
    public void SetHeader(string name, string value) => _n.SetHeader(name, value);
    public void RemoveHeader(string name) => _n.RemoveHeader(name);
}

public sealed class CoreWebView2HttpResponseHeaders
{
    private readonly ICoreWebView2HttpResponseHeaders _n;
    internal CoreWebView2HttpResponseHeaders(ICoreWebView2HttpResponseHeaders n) => _n = n;

    public void AppendHeader(string name, string value) => _n.AppendHeader(name, value);
    public bool Contains(string name) => _n.Contains(name);
    public string GetHeader(string name) => _n.GetHeader(name);
}

public sealed class CoreWebView2WebResourceRequest
{
    internal ICoreWebView2WebResourceRequest Native { get; }
    internal CoreWebView2WebResourceRequest(ICoreWebView2WebResourceRequest n) => Native = n;

    public string Uri { get => Native.get_Uri(); set => Native.put_Uri(value); }
    public string Method { get => Native.get_Method(); set => Native.put_Method(value); }
    public CoreWebView2HttpRequestHeaders Headers => new(Native.get_Headers());

    /// <summary>The request body, or null when there is none. The bytes are copied out of the native stream.</summary>
    public Stream? Content
    {
        get
        {
            var s = Native.get_Content();
            return s == null ? null : new MemoryStream(ComStreamHelper.ReadAll(s), writable: false);
        }
    }
}

public sealed class CoreWebView2WebResourceResponse
{
    internal ICoreWebView2WebResourceResponse Native { get; }
    internal CoreWebView2WebResourceResponse(ICoreWebView2WebResourceResponse n) => Native = n;

    public int StatusCode { get => Native.get_StatusCode(); set => Native.put_StatusCode(value); }
    public string ReasonPhrase { get => Native.get_ReasonPhrase(); set => Native.put_ReasonPhrase(value); }
    public CoreWebView2HttpResponseHeaders Headers => new(Native.get_Headers());

    public Stream? Content
    {
        get
        {
            var s = Native.get_Content();
            return s == null ? null : new MemoryStream(ComStreamHelper.ReadAll(s), writable: false);
        }
    }
}

public sealed class CoreWebView2WebResourceRequestedEventArgs : EventArgs
{
    private readonly ICoreWebView2WebResourceRequestedEventArgs _n;
    internal CoreWebView2WebResourceRequestedEventArgs(ICoreWebView2WebResourceRequestedEventArgs n) => _n = n;

    public CoreWebView2WebResourceRequest Request => new(_n.get_Request());
    public CoreWebView2WebResourceContext ResourceContext => _n.get_ResourceContext();

    public CoreWebView2WebResourceResponse? Response
    {
        get { var r = _n.get_Response(); return r == null ? null : new CoreWebView2WebResourceResponse(r); }
        set => _n.put_Response(value?.Native!);
    }

    public CoreWebView2Deferral GetDeferral() => new(_n.GetDeferral());
}

public sealed class CoreWebView2MoveFocusRequestedEventArgs : EventArgs
{
    private readonly ICoreWebView2MoveFocusRequestedEventArgs _n;
    internal CoreWebView2MoveFocusRequestedEventArgs(ICoreWebView2MoveFocusRequestedEventArgs n) => _n = n;

    public CoreWebView2MoveFocusReason Reason => _n.get_Reason();
    public bool Handled { get => _n.get_Handled(); set => _n.put_Handled(value); }
}
