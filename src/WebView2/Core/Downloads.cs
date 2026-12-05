#nullable enable
using System;
using System.Globalization;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed class CoreWebView2DownloadOperation
{
    private readonly ICoreWebView2DownloadOperation _n;
    private NativeEvent<EventArgs>? _bytesReceivedChanged, _estimatedEndTimeChanged, _stateChanged;

    internal CoreWebView2DownloadOperation(ICoreWebView2DownloadOperation n) => _n = n;

    public string Uri => _n.get_Uri();
    public string ContentDisposition => _n.get_ContentDisposition();
    public string MimeType => _n.get_MimeType();
    /// <summary>Total size, or null when the server did not say.</summary>
    public long? TotalBytesToReceive { get { long v = _n.get_TotalBytesToReceive(); return v < 0 ? null : v; } }
    public long BytesReceived => _n.get_BytesReceived();
    public string ResultFilePath => _n.get_ResultFilePath();
    public CoreWebView2DownloadState State => _n.get_State();
    public CoreWebView2DownloadInterruptReason InterruptReason => _n.get_InterruptReason();
    public bool CanResume => _n.get_CanResume();

    /// <summary>Estimated finish time, or <see cref="DateTime.MinValue"/> when unknown.</summary>
    public DateTime EstimatedEndTime
    {
        get
        {
            string s = _n.get_EstimatedEndTime();
            return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d) ? d : DateTime.MinValue;
        }
    }

    public void Cancel() => _n.Cancel();
    public void Pause() => _n.Pause();
    public void Resume() => _n.Resume();

    public event EventHandler<EventArgs>? BytesReceivedChanged
    {
        add => (_bytesReceivedChanged ??= new(this,
            raise => { _n.add_BytesReceivedChanged(new BytesReceivedChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_BytesReceivedChanged(t))).Add(value);
        remove => _bytesReceivedChanged?.Remove(value);
    }

    public event EventHandler<EventArgs>? EstimatedEndTimeChanged
    {
        add => (_estimatedEndTimeChanged ??= new(this,
            raise => { _n.add_EstimatedEndTimeChanged(new EstimatedEndTimeChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_EstimatedEndTimeChanged(t))).Add(value);
        remove => _estimatedEndTimeChanged?.Remove(value);
    }

    public event EventHandler<EventArgs>? StateChanged
    {
        add => (_stateChanged ??= new(this,
            raise => { _n.add_StateChanged(new StateChangedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => _n.remove_StateChanged(t))).Add(value);
        remove => _stateChanged?.Remove(value);
    }
}

public sealed class CoreWebView2DownloadStartingEventArgs : EventArgs
{
    private readonly ICoreWebView2DownloadStartingEventArgs _n;
    private CoreWebView2DownloadOperation? _operation;
    internal CoreWebView2DownloadStartingEventArgs(ICoreWebView2DownloadStartingEventArgs n) => _n = n;

    public CoreWebView2DownloadOperation DownloadOperation => _operation ??= new CoreWebView2DownloadOperation(_n.get_DownloadOperation());
    public bool Cancel { get => _n.get_Cancel(); set => _n.put_Cancel(value); }
    /// <summary>Where to save the file. Set it to skip the default save dialog.</summary>
    public string ResultFilePath { get => _n.get_ResultFilePath(); set => _n.put_ResultFilePath(value); }
    /// <summary>True to suppress the default download UI.</summary>
    public bool Handled { get => _n.get_Handled(); set => _n.put_Handled(value); }
    public CoreWebView2Deferral GetDeferral() => new(_n.GetDeferral());
}
