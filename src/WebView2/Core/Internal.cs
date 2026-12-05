#nullable enable
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Microsoft.Web.WebView2.Core;

internal static class Hr
{
    public static void Check(int hr)
    {
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
    }

    public static Exception ToException(int hr, string what) =>
        Marshal.GetExceptionForHR(hr) ?? new COMException(what, hr);

    /// <summary>Turns a (HRESULT, result) completion callback into a Task.</summary>
    public static TaskCompletionSource<T> NewTcs<T>() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static void Complete<T>(TaskCompletionSource<T> tcs, int hr, string what, Func<T> result)
    {
        if (hr < 0) { tcs.TrySetException(ToException(hr, what)); return; }
        try { tcs.TrySetResult(result()); }
        catch (Exception ex) { tcs.TrySetException(ex); }
    }
}

/// <summary>
/// Lazily subscribes to a native event when the first managed handler is added and unsubscribes when the last is removed.
/// </summary>
internal sealed class NativeEvent<TArgs> where TArgs : EventArgs
{
    private readonly object _owner;
    private readonly Func<Action<TArgs>, long> _subscribe;
    private readonly Action<long> _unsubscribe;
    private readonly object _gate = new();
    private EventHandler<TArgs>? _handlers;
    private long _token;
    private bool _subscribed;

    public NativeEvent(object owner, Func<Action<TArgs>, long> subscribe, Action<long> unsubscribe)
    {
        _owner = owner;
        _subscribe = subscribe;
        _unsubscribe = unsubscribe;
    }

    public void Add(EventHandler<TArgs>? handler)
    {
        if (handler == null) return;
        lock (_gate)
        {
            if (!_subscribed)
            {
                _token = _subscribe(Raise);
                _subscribed = true;
            }
            _handlers += handler;
        }
    }

    public void Remove(EventHandler<TArgs>? handler)
    {
        if (handler == null) return;
        lock (_gate)
        {
            _handlers -= handler;
            if (_handlers == null && _subscribed)
            {
                _unsubscribe(_token);
                _subscribed = false;
            }
        }
    }

    private void Raise(TArgs args) => _handlers?.Invoke(_owner, args);
}

/// <summary>EventArgs for events whose native args carry no data.</summary>
public sealed class CoreWebView2NoData : EventArgs
{
    internal static readonly CoreWebView2NoData Instance = new();
}
