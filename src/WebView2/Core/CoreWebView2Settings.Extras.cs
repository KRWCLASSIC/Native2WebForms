#nullable enable
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed partial class CoreWebView2Settings
{
    public bool IsPasswordAutosaveEnabled
    {
        get => ((ICoreWebView2Settings4)_n).get_IsPasswordAutosaveEnabled();
        set => ((ICoreWebView2Settings4)_n).put_IsPasswordAutosaveEnabled(value);
    }

    public bool IsGeneralAutofillEnabled
    {
        get => ((ICoreWebView2Settings4)_n).get_IsGeneralAutofillEnabled();
        set => ((ICoreWebView2Settings4)_n).put_IsGeneralAutofillEnabled(value);
    }

    public bool IsPinchZoomEnabled
    {
        get => ((ICoreWebView2Settings5)_n).get_IsPinchZoomEnabled();
        set => ((ICoreWebView2Settings5)_n).put_IsPinchZoomEnabled(value);
    }

    public bool IsSwipeNavigationEnabled
    {
        get => ((ICoreWebView2Settings6)_n).get_IsSwipeNavigationEnabled();
        set => ((ICoreWebView2Settings6)_n).put_IsSwipeNavigationEnabled(value);
    }

    public CoreWebView2PdfToolbarItems HiddenPdfToolbarItems
    {
        get => ((ICoreWebView2Settings7)_n).get_HiddenPdfToolbarItems();
        set => ((ICoreWebView2Settings7)_n).put_HiddenPdfToolbarItems(value);
    }

    public bool IsReputationCheckingRequired
    {
        get => ((ICoreWebView2Settings8)_n).get_IsReputationCheckingRequired();
        set => ((ICoreWebView2Settings8)_n).put_IsReputationCheckingRequired(value);
    }

    public bool IsNonClientRegionSupportEnabled
    {
        get => ((ICoreWebView2Settings9)_n).get_IsNonClientRegionSupportEnabled();
        set => ((ICoreWebView2Settings9)_n).put_IsNonClientRegionSupportEnabled(value);
    }
}
