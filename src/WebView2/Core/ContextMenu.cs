#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed class CoreWebView2ContextMenuItem
{
    internal ICoreWebView2ContextMenuItem Native { get; }
    private NativeEvent<EventArgs>? _customItemSelected;

    internal CoreWebView2ContextMenuItem(ICoreWebView2ContextMenuItem n) => Native = n;

    public string Name => Native.get_Name();
    public string Label => Native.get_Label();
    public int CommandId => Native.get_CommandId();
    public string ShortcutKeyDescription => Native.get_ShortcutKeyDescription();
    public CoreWebView2ContextMenuItemKind Kind => Native.get_Kind();
    public bool IsEnabled { get => Native.get_IsEnabled(); set => Native.put_IsEnabled(value); }
    public bool IsChecked { get => Native.get_IsChecked(); set => Native.put_IsChecked(value); }
    public IList<CoreWebView2ContextMenuItem> Children => new ContextMenuItemList(Native.get_Children());

    /// <summary>Raised when the user picks an item you created (not one of the built-in commands).</summary>
    public event EventHandler<EventArgs>? CustomItemSelected
    {
        add => (_customItemSelected ??= new(this,
            raise => { Native.add_CustomItemSelected(new CustomItemSelectedEventCallback((_, _) => raise(EventArgs.Empty)), out long t); return t; },
            t => Native.remove_CustomItemSelected(t))).Add(value);
        remove => _customItemSelected?.Remove(value);
    }
}

/// <summary>Live view over the native menu item collection: inserts and removals change the menu that is shown.</summary>
public sealed class ContextMenuItemList : IList<CoreWebView2ContextMenuItem>
{
    private readonly ICoreWebView2ContextMenuItemCollection _n;
    internal ContextMenuItemList(ICoreWebView2ContextMenuItemCollection n) => _n = n;

    public int Count => (int)_n.get_Count();
    public bool IsReadOnly => false;

    public CoreWebView2ContextMenuItem this[int index]
    {
        get => new(_n.GetValueAtIndex((uint)index));
        set { _n.RemoveValueAtIndex((uint)index); _n.InsertValueAtIndex((uint)index, value.Native); }
    }

    public void Add(CoreWebView2ContextMenuItem item) => _n.InsertValueAtIndex((uint)Count, item.Native);
    public void Insert(int index, CoreWebView2ContextMenuItem item) => _n.InsertValueAtIndex((uint)index, item.Native);
    public void RemoveAt(int index) => _n.RemoveValueAtIndex((uint)index);
    public void Clear() { for (int i = Count - 1; i >= 0; i--) _n.RemoveValueAtIndex((uint)i); }

    public int IndexOf(CoreWebView2ContextMenuItem item)
    {
        for (int i = 0; i < Count; i++)
        {
            var c = this[i];
            if (c.CommandId == item.CommandId && c.Name == item.Name && c.Label == item.Label) return i;
        }
        return -1;
    }

    public bool Contains(CoreWebView2ContextMenuItem item) => IndexOf(item) >= 0;
    public bool Remove(CoreWebView2ContextMenuItem item) { int i = IndexOf(item); if (i < 0) return false; RemoveAt(i); return true; }
    public void CopyTo(CoreWebView2ContextMenuItem[] array, int arrayIndex) { for (int i = 0; i < Count; i++) array[arrayIndex + i] = this[i]; }
    public IEnumerator<CoreWebView2ContextMenuItem> GetEnumerator() { for (int i = 0; i < Count; i++) yield return this[i]; }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class CoreWebView2ContextMenuTargetInfo
{
    private readonly ICoreWebView2ContextMenuTarget _n;
    internal CoreWebView2ContextMenuTargetInfo(ICoreWebView2ContextMenuTarget n) => _n = n;

    public CoreWebView2ContextMenuTargetKind Kind => _n.get_Kind();
    public bool IsEditable => _n.get_IsEditable();
    public bool IsRequestedForMainFrame => _n.get_IsRequestedForMainFrame();
    public string PageUri => _n.get_PageUri();
    public string FrameUri => _n.get_FrameUri();
    public bool HasLinkUri => _n.get_HasLinkUri();
    public string LinkUri => _n.get_LinkUri();
    public bool HasLinkText => _n.get_HasLinkText();
    public string LinkText => _n.get_LinkText();
    public bool HasSourceUri => _n.get_HasSourceUri();
    public string SourceUri => _n.get_SourceUri();
    public bool HasSelection => _n.get_HasSelection();
    public string SelectionText => _n.get_SelectionText();
}

public sealed class CoreWebView2ContextMenuRequestedEventArgs : EventArgs
{
    private readonly ICoreWebView2ContextMenuRequestedEventArgs _n;
    internal CoreWebView2ContextMenuRequestedEventArgs(ICoreWebView2ContextMenuRequestedEventArgs n) => _n = n;

    /// <summary>The items about to be shown. Add, insert or remove to customize the menu.</summary>
    public IList<CoreWebView2ContextMenuItem> MenuItems => new ContextMenuItemList(_n.get_MenuItems());
    public CoreWebView2ContextMenuTargetInfo ContextMenuTarget => new(_n.get_ContextMenuTarget());
    public Point Location { get { var p = _n.get_Location(); return new Point(p.X, p.Y); } }
    /// <summary>Set to a command id to run it instead of showing the menu (together with Handled).</summary>
    public int SelectedCommandId { get => _n.get_SelectedCommandId(); set => _n.put_SelectedCommandId(value); }
    /// <summary>True when you show your own menu instead of the built-in one.</summary>
    public bool Handled { get => _n.get_Handled(); set => _n.put_Handled(value); }
    public CoreWebView2Deferral GetDeferral() => new(_n.GetDeferral());
}
