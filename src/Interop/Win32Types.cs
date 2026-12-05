#nullable enable
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Native2WebForms.Interop;

[StructLayout(LayoutKind.Sequential)]
public struct RECT
{
    public int Left, Top, Right, Bottom;

    public RECT(int left, int top, int right, int bottom)
    {
        Left = left; Top = top; Right = right; Bottom = bottom;
    }

    public static RECT FromRectangle(Rectangle r) => new(r.Left, r.Top, r.Right, r.Bottom);
    public Rectangle ToRectangle() => new(Left, Top, Right - Left, Bottom - Top);
}

[StructLayout(LayoutKind.Sequential)]
public struct POINT
{
    public int X, Y;
}

[StructLayout(LayoutKind.Sequential)]
public struct SIZE
{
    public int Width, Height;
}

[StructLayout(LayoutKind.Sequential)]
public struct STATSTG
{
    public nint pwcsName;
    public uint type;
    public ulong cbSize;
    public long mtime;
    public long ctime;
    public long atime;
    public uint grfMode;
    public uint grfLocksSupported;
    public Guid clsid;
    public uint grfStateBits;
    public uint reserved;
}

/// <summary>
/// ISequentialStream (OLE). WebView2 uses IStream for response bodies, request bodies and capture targets.
/// The count out-parameters are raw pointers on purpose: COM allows callers to pass NULL for them (WebView2 does for
/// Write), and a managed `out` parameter would fault when the stub writes the value through that null pointer.
/// </summary>
[GeneratedComInterface]
[Guid("0C733A30-2A1C-11CE-ADE5-00AA0044773D")]
public partial interface ISequentialStream
{
    [PreserveSig] int Read(nint pv, uint cb, nint pcbRead);
    [PreserveSig] int Write(nint pv, uint cb, nint pcbWritten);
}

[GeneratedComInterface]
[Guid("0000000C-0000-0000-C000-000000000046")]
public partial interface IStream : ISequentialStream
{
    [PreserveSig] int Seek(long dlibMove, uint dwOrigin, nint plibNewPosition);
    [PreserveSig] int SetSize(ulong libNewSize);
    [PreserveSig] int CopyTo(IStream pstm, ulong cb, nint pcbRead, nint pcbWritten);
    [PreserveSig] int Commit(uint grfCommitFlags);
    [PreserveSig] int Revert();
    [PreserveSig] int LockRegion(ulong libOffset, ulong cb, uint dwLockType);
    [PreserveSig] int UnlockRegion(ulong libOffset, ulong cb, uint dwLockType);
    [PreserveSig] int Stat(out STATSTG pstatstg, uint grfStatFlag);
    [PreserveSig] int Clone(out IStream ppstm);
}

/// <summary>A managed, in-memory IStream. Used to hand response bodies to WebView2 and to receive CapturePreview output.</summary>
[GeneratedComClass]
public sealed partial class MemoryComStream : IStream
{
    private const int S_OK = 0;
    private const int S_FALSE = 1;
    private const int E_NOTIMPL = unchecked((int)0x80004001);
    private const int STG_E_INVALIDFUNCTION = unchecked((int)0x80030001);
    private const int STG_E_INVALIDPARAMETER = unchecked((int)0x80030057);

    private byte[] _buffer;
    private int _length;
    private int _position;
    public MemoryComStream() : this(Array.Empty<byte>()) { }

    public MemoryComStream(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _buffer = data;
        _length = data.Length;
    }

    /// <summary>Copy of the bytes written/held so far.</summary>
    public byte[] ToArray() => _buffer.AsSpan(0, _length).ToArray();

    private static unsafe void Store(nint target, uint value) { if (target != 0) *(uint*)target = value; }
    private static unsafe void Store(nint target, ulong value) { if (target != 0) *(ulong*)target = value; }

    public int Read(nint pv, uint cb, nint pcbRead)
    {
        int n = (int)Math.Min(cb, (uint)Math.Max(0, _length - _position));
        if (n > 0)
        {
            Marshal.Copy(_buffer, _position, pv, n);
            _position += n;
        }
        Store(pcbRead, (uint)n);
        return n < cb ? S_FALSE : S_OK;
    }

    public int Write(nint pv, uint cb, nint pcbWritten)
    {
        int end = checked(_position + (int)cb);
        if (end > _buffer.Length)
            Array.Resize(ref _buffer, Math.Max(end, _buffer.Length * 2));
        Marshal.Copy(pv, _buffer, _position, (int)cb);
        _position = end;
        if (end > _length) _length = end;
        Store(pcbWritten, cb);
        return S_OK;
    }

    public int Seek(long dlibMove, uint dwOrigin, nint plibNewPosition)
    {
        long basePos = dwOrigin switch { 0 => 0, 1 => _position, 2 => _length, _ => -1 };
        if (basePos < 0) { Store(plibNewPosition, (ulong)_position); return STG_E_INVALIDFUNCTION; }
        long target = basePos + dlibMove;
        if (target < 0 || target > int.MaxValue) { Store(plibNewPosition, (ulong)_position); return STG_E_INVALIDFUNCTION; }
        _position = (int)target;
        Store(plibNewPosition, (ulong)_position);
        return S_OK;
    }

    public int SetSize(ulong libNewSize)
    {
        if (libNewSize > int.MaxValue) return STG_E_INVALIDPARAMETER;
        int size = (int)libNewSize;
        if (size > _buffer.Length) Array.Resize(ref _buffer, size);
        _length = size;
        if (_position > size) _position = size;
        return S_OK;
    }

    public unsafe int CopyTo(IStream pstm, ulong cb, nint pcbRead, nint pcbWritten)
    {
        int n = (int)Math.Min(cb, (ulong)Math.Max(0, _length - _position));
        Store(pcbRead, (ulong)n);
        Store(pcbWritten, 0UL);
        if (n > 0)
        {
            uint written = 0;
            int hr;
            fixed (byte* p = &_buffer[_position])
                hr = pstm.Write((nint)p, (uint)n, (nint)(&written));
            Store(pcbWritten, (ulong)written);
            if (hr < 0) return hr;
            _position += n;
        }
        return S_OK;
    }

    public int Commit(uint grfCommitFlags) => S_OK;
    public int Revert() => E_NOTIMPL;
    public int LockRegion(ulong libOffset, ulong cb, uint dwLockType) => STG_E_INVALIDFUNCTION;
    public int UnlockRegion(ulong libOffset, ulong cb, uint dwLockType) => STG_E_INVALIDFUNCTION;

    public int Stat(out STATSTG pstatstg, uint grfStatFlag)
    {
        pstatstg = default;
        pstatstg.type = 2; // STGTY_STREAM
        pstatstg.cbSize = (ulong)_length;
        return S_OK;
    }

    public int Clone(out IStream ppstm)
    {
        var copy = new MemoryComStream(ToArray()) { _position = _position };
        ppstm = copy;
        return S_OK;
    }
}

/// <summary>Helpers for working with native IStream objects returned by WebView2.</summary>
public static class ComStreamHelper
{
    public static unsafe byte[] ReadAll(IStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        // Streams handed out by WebView2 can already be positioned at their end (it has read them itself): rewind first.
        // Not every stream is seekable, so a failing Seek is not an error.
        _ = stream.Seek(0, 0 /* STREAM_SEEK_SET */, 0);
        using var ms = new System.IO.MemoryStream();
        var chunk = new byte[64 * 1024];
        fixed (byte* p = chunk)
        {
            while (true)
            {
                uint read = 0;
                int hr = stream.Read((nint)p, (uint)chunk.Length, (nint)(&read));
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                if (read == 0) break;
                ms.Write(chunk, 0, (int)read);
            }
        }
        return ms.ToArray();
    }
}
