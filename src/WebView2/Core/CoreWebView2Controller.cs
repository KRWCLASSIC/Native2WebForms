#nullable enable
using System;
using System.Drawing;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed class CoreWebView2Controller
{
    private readonly ICoreWebView2Controller _n;
    private CoreWebView2? _core;
    private readonly NativeEvent<EventArgs> _zoomFactorChanged;
    private readonly NativeEvent<CoreWebView2MoveFocusRequestedEventArgs> _moveFocusRequested;
    private readonly NativeEvent<EventArgs> _gotFocus;
    private readonly NativeEvent<EventArgs> _lostFocus;

    internal CoreWebView2Environment Environment { get; }

    internal CoreWebView2Controller(ICoreWebView2Controller n, CoreWebView2Environment environment)
    {
        _n = n;
        Environment = environment;

        _zoomFactorChanged = new(this,
            raise => { _n.add_ZoomFactorChanged(new ZoomFactorChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_ZoomFactorChanged(t));
        _moveFocusRequested = new(this,
            raise => { _n.add_MoveFocusRequested(new MoveFocusRequestedEventCallback((_, a) => raise(new CoreWebView2MoveFocusRequestedEventArgs(a))), out long t); return t; },
            t => _n.remove_MoveFocusRequested(t));
        _gotFocus = new(this,
            raise => { _n.add_GotFocus(new FocusChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_GotFocus(t));
        _lostFocus = new(this,
            raise => { _n.add_LostFocus(new FocusChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_LostFocus(t));
    }

    public CoreWebView2 CoreWebView2 => _core ??= CreateCore();

    private CoreWebView2 CreateCore()
    {
        var core = new CoreWebView2(_n.get_CoreWebView2(), Environment);
        Native2WebForms.Native2WebFormsConfig.TrackBrowserProcess(core.BrowserProcessId);
        return core;
    }

    public bool IsVisible { get => _n.get_IsVisible(); set => _n.put_IsVisible(value); }
    public Rectangle Bounds { get => _n.get_Bounds().ToRectangle(); set => _n.put_Bounds(RECT.FromRectangle(value)); }
    public double ZoomFactor { get => _n.get_ZoomFactor(); set => _n.put_ZoomFactor(value); }
    public IntPtr ParentWindow { get => _n.get_ParentWindow(); set => _n.put_ParentWindow(value); }

    public Color DefaultBackgroundColor
    {
        get { var c = ((ICoreWebView2Controller2)_n).get_DefaultBackgroundColor(); return Color.FromArgb(c.A, c.R, c.G, c.B); }
        set => ((ICoreWebView2Controller2)_n).put_DefaultBackgroundColor(new CoreWebView2Color { A = value.A, R = value.R, G = value.G, B = value.B });
    }

    public double RasterizationScale
    {
        get => ((ICoreWebView2Controller3)_n).get_RasterizationScale();
        set => ((ICoreWebView2Controller3)_n).put_RasterizationScale(value);
    }

    public bool ShouldDetectMonitorScaleChanges
    {
        get => ((ICoreWebView2Controller3)_n).get_ShouldDetectMonitorScaleChanges();
        set => ((ICoreWebView2Controller3)_n).put_ShouldDetectMonitorScaleChanges(value);
    }

    public bool AllowExternalDrop
    {
        get => ((ICoreWebView2Controller4)_n).get_AllowExternalDrop();
        set => ((ICoreWebView2Controller4)_n).put_AllowExternalDrop(value);
    }

    public void SetBoundsAndZoomFactor(Rectangle bounds, double zoomFactor) =>
        _n.SetBoundsAndZoomFactor(RECT.FromRectangle(bounds), zoomFactor);

    public void MoveFocus(CoreWebView2MoveFocusReason reason) => _n.MoveFocus(reason);
    public void NotifyParentWindowPositionChanged() => _n.NotifyParentWindowPositionChanged();
    public void Close() => _n.Close();

    public event EventHandler<EventArgs>? ZoomFactorChanged { add => _zoomFactorChanged.Add(value); remove => _zoomFactorChanged.Remove(value); }
    public event EventHandler<CoreWebView2MoveFocusRequestedEventArgs>? MoveFocusRequested { add => _moveFocusRequested.Add(value); remove => _moveFocusRequested.Remove(value); }
    public event EventHandler<EventArgs>? GotFocus { add => _gotFocus.Add(value); remove => _gotFocus.Remove(value); }
    public event EventHandler<EventArgs>? LostFocus { add => _lostFocus.Add(value); remove => _lostFocus.Remove(value); }
}
