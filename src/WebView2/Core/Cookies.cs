#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Native2WebForms.Interop;

namespace Microsoft.Web.WebView2.Core;

public sealed class CoreWebView2Cookie
{
    internal ICoreWebView2Cookie Native { get; }
    internal CoreWebView2Cookie(ICoreWebView2Cookie n) => Native = n;

    public string Name => Native.get_Name();
    public string Value { get => Native.get_Value(); set => Native.put_Value(value); }
    public string Domain => Native.get_Domain();
    public string Path => Native.get_Path();
    public bool IsHttpOnly { get => Native.get_IsHttpOnly(); set => Native.put_IsHttpOnly(value); }
    public CoreWebView2CookieSameSiteKind SameSite { get => Native.get_SameSite(); set => Native.put_SameSite(value); }
    public bool IsSecure { get => Native.get_IsSecure(); set => Native.put_IsSecure(value); }
    public bool IsSession => Native.get_IsSession();

    /// <summary>Expiry time (UTC). <see cref="DateTime.MinValue"/> for a session cookie.</summary>
    public DateTime Expires
    {
        get
        {
            double e = Native.get_Expires();
            return e < 0 ? DateTime.MinValue : DateTimeOffset.FromUnixTimeMilliseconds((long)(e * 1000)).UtcDateTime;
        }
        set
        {
            Native.put_Expires(value == DateTime.MinValue ? -1 : new DateTimeOffset(value.ToUniversalTime()).ToUnixTimeMilliseconds() / 1000.0);
        }
    }
}

public sealed class CoreWebView2CookieManager
{
    private readonly ICoreWebView2CookieManager _n;
    internal CoreWebView2CookieManager(ICoreWebView2CookieManager n) => _n = n;

    public CoreWebView2Cookie CreateCookie(string name, string value, string domain, string path) =>
        new(_n.CreateCookie(name, value, domain, path));

    public CoreWebView2Cookie CopyCookie(CoreWebView2Cookie cookie) => new(_n.CopyCookie(cookie.Native));

    /// <summary>All cookies that would be sent to <paramref name="uri"/>; null or empty returns every cookie of the profile.</summary>
    public Task<List<CoreWebView2Cookie>> GetCookiesAsync(string? uri)
    {
        var tcs = Hr.NewTcs<List<CoreWebView2Cookie>>();
        _n.GetCookies(uri!, new GetCookiesCompletedCallback((hr, list) =>
            Hr.Complete(tcs, hr, "GetCookies failed", () =>
            {
                var result = new List<CoreWebView2Cookie>();
                uint count = list.get_Count();
                for (uint i = 0; i < count; i++) result.Add(new CoreWebView2Cookie(list.GetValueAtIndex(i)));
                return result;
            })));
        return tcs.Task;
    }

    public void AddOrUpdateCookie(CoreWebView2Cookie cookie) => _n.AddOrUpdateCookie(cookie.Native);
    public void DeleteCookie(CoreWebView2Cookie cookie) => _n.DeleteCookie(cookie.Native);
    public void DeleteCookies(string name, string uri) => _n.DeleteCookies(name, uri);
    public void DeleteCookiesWithDomainAndPath(string name, string domain, string path) => _n.DeleteCookiesWithDomainAndPath(name, domain, path);
    public void DeleteAllCookies() => _n.DeleteAllCookies();
}
