#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed class CoreWebView2BrowserProcessExitedEventArgs : EventArgs
{
    private readonly ICoreWebView2BrowserProcessExitedEventArgs _n;
    internal CoreWebView2BrowserProcessExitedEventArgs(ICoreWebView2BrowserProcessExitedEventArgs n) => _n = n;

    public CoreWebView2BrowserProcessExitKind BrowserProcessExitKind => _n.get_BrowserProcessExitKind();
    public uint BrowserProcessId => _n.get_BrowserProcessId();
}

public sealed partial class CoreWebView2Environment
{
    private NativeEvent<CoreWebView2BrowserProcessExitedEventArgs>? _browserProcessExited;

    /// <summary>The user data folder this environment is using.</summary>
    public string UserDataFolder => ((ICoreWebView2Environment7)Native).get_UserDataFolder();

    public CoreWebView2PrintSettings CreatePrintSettings() =>
        new(((ICoreWebView2Environment6)Native).CreatePrintSettings());

    /// <summary>A context-menu item you can add in <c>ContextMenuRequested</c>. <paramref name="iconStream"/> may be null.</summary>
    public CoreWebView2ContextMenuItem CreateContextMenuItem(string label, Stream? iconStream, CoreWebView2ContextMenuItemKind kind)
    {
        IStream? icon = null;
        if (iconStream != null)
        {
            using var ms = new MemoryStream();
            iconStream.CopyTo(ms);
            icon = new MemoryComStream(ms.ToArray());
        }
        return new CoreWebView2ContextMenuItem(((ICoreWebView2Environment9)Native).CreateContextMenuItem(label, icon!, kind));
    }

    /// <summary>A request to hand to <see cref="CoreWebView2.NavigateWithWebResourceRequest"/> (for example a POST). <paramref name="postData"/> may be null.</summary>
    public CoreWebView2WebResourceRequest CreateWebResourceRequest(string uri, string method, Stream? postData, string headers)
    {
        IStream? body = null;
        if (postData != null)
        {
            using var ms = new MemoryStream();
            postData.CopyTo(ms);
            body = new MemoryComStream(ms.ToArray());
        }
        return new CoreWebView2WebResourceRequest(((ICoreWebView2Environment2)Native).CreateWebResourceRequest(uri, method, body!, headers));
    }

    public CoreWebView2ControllerOptions CreateCoreWebView2ControllerOptions() =>
        new(((ICoreWebView2Environment10)Native).CreateCoreWebView2ControllerOptions());

    /// <summary>Creates the WebView inside <paramref name="parentWindow"/> using a specific profile and/or private mode.</summary>
    public Task<CoreWebView2Controller> CreateCoreWebView2ControllerAsync(IntPtr parentWindow, CoreWebView2ControllerOptions options)
    {
        var tcs = Hr.NewTcs<CoreWebView2Controller>();
        var handler = new CreateCoreWebView2ControllerCompletedCallback((hr, controller) =>
            Hr.Complete(tcs, hr, "CreateCoreWebView2ControllerWithOptions failed", () => new CoreWebView2Controller(controller, this)));
        ((ICoreWebView2Environment10)Native).CreateCoreWebView2ControllerWithOptions(parentWindow, options.Native, handler);
        return tcs.Task;
    }

    /// <summary>Raised when the browser process of this environment exits (normally or by crashing).</summary>
    public event EventHandler<CoreWebView2BrowserProcessExitedEventArgs>? BrowserProcessExited
    {
        add => (_browserProcessExited ??= new(this,
            raise => { ((ICoreWebView2Environment5)Native).add_BrowserProcessExited(new BrowserProcessExitedEventCallback((_, a) => raise(new CoreWebView2BrowserProcessExitedEventArgs(a))), out long t); return t; },
            t => ((ICoreWebView2Environment5)Native).remove_BrowserProcessExited(t))).Add(value);
        remove => _browserProcessExited?.Remove(value);
    }
}
