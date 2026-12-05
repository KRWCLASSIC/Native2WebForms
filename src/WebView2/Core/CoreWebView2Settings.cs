#nullable enable
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed partial class CoreWebView2Settings
{
    private readonly ICoreWebView2Settings _n;
    internal CoreWebView2Settings(ICoreWebView2Settings n) => _n = n;

    public bool IsScriptEnabled { get => _n.get_IsScriptEnabled(); set => _n.put_IsScriptEnabled(value); }
    public bool IsWebMessageEnabled { get => _n.get_IsWebMessageEnabled(); set => _n.put_IsWebMessageEnabled(value); }
    public bool AreDefaultScriptDialogsEnabled { get => _n.get_AreDefaultScriptDialogsEnabled(); set => _n.put_AreDefaultScriptDialogsEnabled(value); }
    public bool IsStatusBarEnabled { get => _n.get_IsStatusBarEnabled(); set => _n.put_IsStatusBarEnabled(value); }
    public bool AreDevToolsEnabled { get => _n.get_AreDevToolsEnabled(); set => _n.put_AreDevToolsEnabled(value); }
    public bool AreDefaultContextMenusEnabled { get => _n.get_AreDefaultContextMenusEnabled(); set => _n.put_AreDefaultContextMenusEnabled(value); }
    public bool AreHostObjectsAllowed { get => _n.get_AreHostObjectsAllowed(); set => _n.put_AreHostObjectsAllowed(value); }
    public bool IsZoomControlEnabled { get => _n.get_IsZoomControlEnabled(); set => _n.put_IsZoomControlEnabled(value); }
    public bool IsBuiltInErrorPageEnabled { get => _n.get_IsBuiltInErrorPageEnabled(); set => _n.put_IsBuiltInErrorPageEnabled(value); }

    // ICoreWebView2Settings2 / 3 (present on any current WebView2 runtime)
    public string UserAgent
    {
        get => ((ICoreWebView2Settings2)_n).get_UserAgent();
        set => ((ICoreWebView2Settings2)_n).put_UserAgent(value);
    }

    public bool AreBrowserAcceleratorKeysEnabled
    {
        get => ((ICoreWebView2Settings3)_n).get_AreBrowserAcceleratorKeysEnabled();
        set => ((ICoreWebView2Settings3)_n).put_AreBrowserAcceleratorKeysEnabled(value);
    }
}
