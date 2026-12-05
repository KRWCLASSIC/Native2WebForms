#nullable enable
using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace Microsoft.Web.WebView2.WinForms;

public sealed class CoreWebView2InitializationCompletedEventArgs : EventArgs
{
    internal CoreWebView2InitializationCompletedEventArgs(Exception? ex) => InitializationException = ex;
    public bool IsSuccess => InitializationException == null;
    public Exception? InitializationException { get; }
}

/// <summary>
/// Drop-in for Microsoft.Web.WebView2.WinForms.WebView2 that works under NativeAOT.
/// Same namespace and member names, so existing WinForms code compiles unchanged.
/// </summary>
[ToolboxItem(true)]
public class WebView2 : Control
{
    private CoreWebView2Controller? _controller;
    private Task? _initTask;
    private Uri? _pendingSource;
    private double _pendingZoom = 1.0;
    // null until the app sets DefaultBackgroundColor; an unset value must not override WEBVIEW2_DEFAULT_BACKGROUND_COLOR
    private Color? _backColorOverride;

    public WebView2()
    {
        // Same styles as Microsoft's control: WebView2 paints itself, so WinForms must not paint (or erase) behind it.
        SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        TabStop = true;
    }

    /// <summary>
    /// WS_EX_TRANSPARENT, as in Microsoft's control: without it the WebView2 child window is an opaque pane that hides
    /// whatever is painted behind it (DWM backdrops, Acrylic, composition visuals).
    /// </summary>
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00000020; // WS_EX_TRANSPARENT
            return cp;
        }
    }

    // ---- state ----
    [Browsable(false)]
    public CoreWebView2? CoreWebView2 => _controller?.CoreWebView2;

    [Browsable(false)]
    public bool CanGoBack => CoreWebView2?.CanGoBack ?? false;

    [Browsable(false)]
    public bool CanGoForward => CoreWebView2?.CanGoForward ?? false;

    [Category("Behavior")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Uri? Source
    {
        get
        {
            var core = CoreWebView2;
            if (core == null) return _pendingSource;
            var s = core.Source;
            return string.IsNullOrEmpty(s) ? null : new Uri(s);
        }
        set
        {
            _pendingSource = value;
            if (value == null) return;
            if (CoreWebView2 != null) CoreWebView2.Navigate(value.AbsoluteUri);
            else if (IsHandleCreated) _ = EnsureCoreWebView2Async();
        }
    }

    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ZoomFactor
    {
        get => _controller?.ZoomFactor ?? _pendingZoom;
        set { _pendingZoom = value; if (_controller != null) _controller.ZoomFactor = value; }
    }

    /// <summary>Colour shown before the first page paints. Applied once the controller exists.</summary>
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color DefaultBackgroundColor
    {
        get => _controller?.DefaultBackgroundColor ?? _backColorOverride ?? Color.White;
        set { _backColorOverride = value; if (_controller != null) _controller.DefaultBackgroundColor = value; }
    }

    /// <summary>
    /// Which browser folder, user data folder, language, profile and private mode to use when the control creates its own
    /// environment. Set before the first <see cref="EnsureCoreWebView2Async"/> (or before <see cref="Source"/> starts it).
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CoreWebView2CreationProperties? CreationProperties { get; set; }

    // ---- events (forwarded once the core exists) ----
    public event EventHandler<CoreWebView2InitializationCompletedEventArgs>? CoreWebView2InitializationCompleted;
    public event EventHandler<CoreWebView2NavigationStartingEventArgs>? NavigationStarting;
    public event EventHandler<CoreWebView2NavigationCompletedEventArgs>? NavigationCompleted;
    public event EventHandler<CoreWebView2SourceChangedEventArgs>? SourceChanged;
    public event EventHandler<CoreWebView2ContentLoadingEventArgs>? ContentLoading;
    public event EventHandler<CoreWebView2WebMessageReceivedEventArgs>? WebMessageReceived;

    // ---- initialization ----
    /// <summary>
    /// Creates the WebView2 controller inside this control. Safe to call more than once.
    /// Fails (and raises CoreWebView2InitializationCompleted with the exception) if no WebView2 runtime is installed.
    /// </summary>
    public Task EnsureCoreWebView2Async(CoreWebView2Environment? environment = null)
    {
        if (_initTask != null) return _initTask;
        if (!IsHandleCreated) CreateHandle();
        return _initTask = InitializeAsync(environment);
    }

    private async Task InitializeAsync(CoreWebView2Environment? environment)
    {
        try
        {
            var props = CreationProperties;
            environment ??= props != null
                ? await props.CreateEnvironmentAsync().ConfigureAwait(true)
                : await CoreWebView2Environment.CreateAsync().ConfigureAwait(true);

            CoreWebView2Controller controller;
            if (props != null && props.HasControllerOptions)
            {
                var options = environment.CreateCoreWebView2ControllerOptions();
                if (!string.IsNullOrEmpty(props.ProfileName)) options.ProfileName = props.ProfileName;
                options.IsInPrivateModeEnabled = props.IsInPrivateModeEnabled;
                controller = await environment.CreateCoreWebView2ControllerAsync(Handle, options).ConfigureAwait(true);
            }
            else
            {
                controller = await environment.CreateCoreWebView2ControllerAsync(Handle).ConfigureAwait(true);
            }
            _controller = controller;

            controller.Bounds = new Rectangle(Point.Empty, ClientSize);
            controller.IsVisible = Visible;
            controller.ZoomFactor = _pendingZoom;
            if (_backColorOverride is Color background) controller.DefaultBackgroundColor = background;

            var core = controller.CoreWebView2;
            core.NavigationStarting += (_, e) => NavigationStarting?.Invoke(this, e);
            core.NavigationCompleted += (_, e) => NavigationCompleted?.Invoke(this, e);
            core.SourceChanged += (_, e) => SourceChanged?.Invoke(this, e);
            core.ContentLoading += (_, e) => ContentLoading?.Invoke(this, e);
            core.WebMessageReceived += (_, e) => WebMessageReceived?.Invoke(this, e);

            if (_pendingSource != null) core.Navigate(_pendingSource.AbsoluteUri);
            CoreWebView2InitializationCompleted?.Invoke(this, new CoreWebView2InitializationCompletedEventArgs(null));
        }
        catch (Exception ex)
        {
            CoreWebView2InitializationCompleted?.Invoke(this, new CoreWebView2InitializationCompletedEventArgs(ex));
            throw;
        }
    }

    // ---- convenience pass-throughs ----
    public Task<string> ExecuteScriptAsync(string javaScript) => RequireCore().ExecuteScriptAsync(javaScript);
    public void NavigateToString(string htmlContent) => RequireCore().NavigateToString(htmlContent);
    public void Reload() => RequireCore().Reload();
    public void Stop() => RequireCore().Stop();
    public void GoBack() => RequireCore().GoBack();
    public void GoForward() => RequireCore().GoForward();

    private CoreWebView2 RequireCore() =>
        CoreWebView2 ?? throw new InvalidOperationException(
            "CoreWebView2 is not initialized. Await EnsureCoreWebView2Async() (or set Source) first.");

    // ---- control plumbing ----
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode && _pendingSource != null && _initTask == null) _ = EnsureCoreWebView2Async();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_controller != null) _controller.Bounds = new Rectangle(Point.Empty, ClientSize);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (_controller != null) _controller.IsVisible = Visible;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _controller?.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _controller != null)
        {
            var c = _controller;
            _controller = null;
            try { c.Close(); } catch (System.Runtime.InteropServices.COMException) { /* already torn down with the window */ }
        }
        base.Dispose(disposing);
    }
}
