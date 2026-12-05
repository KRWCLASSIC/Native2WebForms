#nullable enable
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

/// <summary>Print options for PrintToPdfAsync / PrintAsync / PrintToPdfStreamAsync. Create with <see cref="CoreWebView2Environment.CreatePrintSettings"/>.</summary>
public sealed class CoreWebView2PrintSettings
{
    internal ICoreWebView2PrintSettings Native { get; }
    internal CoreWebView2PrintSettings(ICoreWebView2PrintSettings n) => Native = n;

    public CoreWebView2PrintOrientation Orientation { get => Native.get_Orientation(); set => Native.put_Orientation(value); }
    public double ScaleFactor { get => Native.get_ScaleFactor(); set => Native.put_ScaleFactor(value); }
    public double PageWidth { get => Native.get_PageWidth(); set => Native.put_PageWidth(value); }
    public double PageHeight { get => Native.get_PageHeight(); set => Native.put_PageHeight(value); }
    public double MarginTop { get => Native.get_MarginTop(); set => Native.put_MarginTop(value); }
    public double MarginBottom { get => Native.get_MarginBottom(); set => Native.put_MarginBottom(value); }
    public double MarginLeft { get => Native.get_MarginLeft(); set => Native.put_MarginLeft(value); }
    public double MarginRight { get => Native.get_MarginRight(); set => Native.put_MarginRight(value); }
    public bool ShouldPrintBackgrounds { get => Native.get_ShouldPrintBackgrounds(); set => Native.put_ShouldPrintBackgrounds(value); }
    public bool ShouldPrintSelectionOnly { get => Native.get_ShouldPrintSelectionOnly(); set => Native.put_ShouldPrintSelectionOnly(value); }
    public bool ShouldPrintHeaderAndFooter { get => Native.get_ShouldPrintHeaderAndFooter(); set => Native.put_ShouldPrintHeaderAndFooter(value); }
    public string HeaderTitle { get => Native.get_HeaderTitle(); set => Native.put_HeaderTitle(value); }
    public string FooterUri { get => Native.get_FooterUri(); set => Native.put_FooterUri(value); }

    // ICoreWebView2PrintSettings2 (printer-targeted printing)
    public string PageRanges { get => ((ICoreWebView2PrintSettings2)Native).get_PageRanges(); set => ((ICoreWebView2PrintSettings2)Native).put_PageRanges(value); }
    public int PagesPerSide { get => ((ICoreWebView2PrintSettings2)Native).get_PagesPerSide(); set => ((ICoreWebView2PrintSettings2)Native).put_PagesPerSide(value); }
    public int Copies { get => ((ICoreWebView2PrintSettings2)Native).get_Copies(); set => ((ICoreWebView2PrintSettings2)Native).put_Copies(value); }
    public CoreWebView2PrintCollation Collation { get => ((ICoreWebView2PrintSettings2)Native).get_Collation(); set => ((ICoreWebView2PrintSettings2)Native).put_Collation(value); }
    public CoreWebView2PrintColorMode ColorMode { get => ((ICoreWebView2PrintSettings2)Native).get_ColorMode(); set => ((ICoreWebView2PrintSettings2)Native).put_ColorMode(value); }
    public CoreWebView2PrintDuplex Duplex { get => ((ICoreWebView2PrintSettings2)Native).get_Duplex(); set => ((ICoreWebView2PrintSettings2)Native).put_Duplex(value); }
    public CoreWebView2PrintMediaSize MediaSize { get => ((ICoreWebView2PrintSettings2)Native).get_MediaSize(); set => ((ICoreWebView2PrintSettings2)Native).put_MediaSize(value); }
    public string PrinterName { get => ((ICoreWebView2PrintSettings2)Native).get_PrinterName(); set => ((ICoreWebView2PrintSettings2)Native).put_PrinterName(value); }
}
