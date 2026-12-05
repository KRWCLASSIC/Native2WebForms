using System.Text;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Playground;

public sealed partial class MainForm
{
    private const string EmbeddedIndex = """
        <!doctype html><html><head><meta charset="utf-8"><title>Embedded page</title>
        <link rel="stylesheet" href="app.css"></head>
        <body>
          <h2>Served from inside the exe</h2>
          <p>This page, its stylesheet and the logo below are produced by C# via WebResourceRequested (no files on disk).</p>
          <img src="logo.svg" width="64" height="64" alt="logo">
          <p>
            <button onclick="window.chrome.webview.postMessage('hello from the page ' + new Date().toLocaleTimeString())">postMessage to C#</button>
            <button onclick="alert('alert works')">alert</button>
            <button onclick="document.getElementById('r').textContent = String(confirm('confirm works?'))">confirm</button>
            <button onclick="document.getElementById('r').textContent = String(prompt('type something','default'))">prompt</button>
            <span id="r"></span>
          </p>
          <p><a href="https://example.com" target="_blank">link with target=_blank (new window request)</a></p>
          <p><input type="file"> (file chooser)</p>
          <p><a href="data.txt" download>download data.txt</a></p>
          <script>
            window.chrome.webview.addEventListener('message', e => { document.title = 'C# said: ' + e.data; });
          </script>
        </body></html>
        """;

    private const string EmbeddedCss = "body{font:16px Segoe UI;margin:24px;background:#1e1e2e;color:#cdd6f4}button{font:inherit;padding:4px 10px;margin:2px}a{color:#89b4fa}";
    private const string EmbeddedLogo = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 64 64'><circle cx='32' cy='32' r='28' fill='#a6e3a1'/><text x='32' y='40' font-size='22' text-anchor='middle' fill='#1e1e2e'>N2W</text></svg>";

    private void BuildWeb()
    {
        var pg = Page("WebView2");

        var c = Add(pg, "web", "WebView2 in a WinForms window",
            "1) 'Embedded page' loads a page produced by C# (no files). 2) Try its buttons: postMessage, alert/confirm/prompt, the new-window link, the file chooser, the download. 3) Try typing a real URL and Go. Press Tab to check focus moves between this web view and WinForms controls.");
        var url = new TextBox { Width = 500, Text = "https://example.com" };
        var web = new WebView2 { Width = 720, Height = 340 };
        c.AddControl(url);
        c.AddControl(web);

        CoreWebView2 Core() => web.CoreWebView2 ?? throw new InvalidOperationException("WebView2 is not initialized");

        web.CoreWebView2InitializationCompleted += (_, e) =>
        {
            if (!e.IsSuccess) { c.Fail(e.InitializationException!); return; }
            var core = web.CoreWebView2!;
            c.Log("initialized, runtime " + core.Environment.BrowserVersionString);
            BeginInvoke(() => core.Navigate("https://app.local/index.html"));
            core.NavigationStarting += (_, a) => c.Log("navigating: " + a.Uri);
            core.NavigationCompleted += (_, a) => c.Log($"navigated ok={a.IsSuccess} status={a.WebErrorStatus}");
            core.DocumentTitleChanged += (_, _) => c.Log("title: " + core.DocumentTitle);
            core.WebMessageReceived += (_, a) => c.Log("message from page: " + a.TryGetWebMessageAsString());
            core.ProcessFailed += (_, a) => c.Log("PROCESS FAILED: " + a.ProcessFailedKind);
            core.NewWindowRequested += (_, a) => { c.Log("new window requested: " + a.Uri); a.Handled = true; core.Navigate(a.Uri); };
            core.AddWebResourceRequestedFilter("https://app.local/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (_, a) =>
            {
                var path = new Uri(a.Request.Uri).AbsolutePath;
                (string mime, string body, int status) = path switch
                {
                    "/" or "/index.html" => ("text/html", EmbeddedIndex, 200),
                    "/app.css" => ("text/css", EmbeddedCss, 200),
                    "/logo.svg" => ("image/svg+xml", EmbeddedLogo, 200),
                    "/data.txt" => ("text/plain", "downloaded from the embedded server\r\n", 200),
                    "/frames.html" => ("text/html", "<html><body style='font:16px Segoe UI'><h3>Page with two iframes</h3><iframe name='inner1' srcdoc='&lt;p&gt;frame one&lt;/p&gt;'></iframe> <iframe name='inner2' srcdoc='&lt;p&gt;frame two&lt;/p&gt;'></iframe></body></html>", 200),
                    _ => ("text/plain", "not found", 404),
                };
                var bytes = Encoding.UTF8.GetBytes(body);
                a.Response = core.Environment.CreateWebResourceResponse(new MemoryStream(bytes), status, status == 200 ? "OK" : "Not Found", $"Content-Type: {mime}; charset=utf-8");
            };
        };
        Shown += async (_, _) =>
        {
            try { await web.EnsureCoreWebView2Async(); }
            catch (Exception ex) { c.Fail(ex); }
        };

        c.AddButton("Embedded page", () => Core().Navigate("https://app.local/index.html"));
        c.AddButton("Go", () => Core().Navigate(url.Text));
        c.AddButton("Back", () => web.GoBack());
        c.AddButton("Forward", () => web.GoForward());
        c.AddButton("Reload", () => web.Reload());
        c.AddButtonAsync("Run JS (title + UA)", async () =>
        {
            c.Log("title = " + await web.ExecuteScriptAsync("document.title"));
            c.Log("UA = " + await web.ExecuteScriptAsync("navigator.userAgent"));
        });
        c.AddButton("Post message to page", () => Core().PostWebMessageAsString("hello from C# " + DateTime.Now.ToLongTimeString()));
        c.AddButton("DevTools", () => Core().OpenDevToolsWindow());
        c.AddButton("Zoom 150%", () => web.ZoomFactor = 1.5);
        c.AddButton("Zoom 100%", () => web.ZoomFactor = 1.0);
        c.AddButton("JS dialogs page", () => Core().NavigateToString("<script>alert('alert');var c=confirm('confirm?');var p=prompt('prompt','x');document.write('confirm='+c+' prompt='+p);</script>"));
        c.AddButton("Virtual host folder", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "n2w-site");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "index.html"), "<html><body style='font:16px Segoe UI'><h2>Served from a folder via virtual host n2w.test</h2></body></html>");
            Core().SetVirtualHostNameToFolderMapping("n2w.test", dir, CoreWebView2HostResourceAccessKind.Allow);
            Core().Navigate("https://n2w.test/index.html");
        });
        c.AddButton("Show data folder", () => c.Log("UserData mode: " + Native2WebForms.Native2WebFormsConfig.UserData));

        // ---- the extended API: each toggle subscribes/unsubscribes a handler, the log shows what WebView2 raises ----
        var api = Add(pg, "web.api", "WebView2 API: cookies, PDF, downloads, dialogs, menus, permissions, frames",
            "Use the web view above (press 'Embedded page' first). Toggle buttons switch a handler on and off; then trigger the matching thing in the page: " +
            "right-click for the menu, click 'alert/confirm/prompt', click the download link, or press the permission button.");

        api.AddButtonAsync("Cookies: add + list", async () =>
        {
            var cm = Core().CookieManager;
            var cookie = cm.CreateCookie("n2w", "hello", "app.local", "/");
            cookie.Expires = DateTime.UtcNow.AddDays(1);
            cm.AddOrUpdateCookie(cookie);
            foreach (var k in await cm.GetCookiesAsync("https://app.local/"))
                api.Log($"cookie {k.Name}={k.Value} domain={k.Domain} secure={k.IsSecure} session={k.IsSession} expires={k.Expires:u}");
        });
        api.AddButton("Cookies: delete", () => { Core().CookieManager.DeleteCookies("n2w", "https://app.local/"); api.Log("deleted cookie n2w"); });

        api.AddButtonAsync("Print page to PDF", async () =>
        {
            string file = Path.Combine(Path.GetTempPath(), "n2w-page.pdf");
            var settings = Core().Environment.CreatePrintSettings();
            settings.ShouldPrintBackgrounds = true;
            bool ok = await Core().PrintToPdfAsync(file, settings);
            api.Log($"PrintToPdf ok={ok}, {(File.Exists(file) ? new FileInfo(file).Length : 0)} bytes -> {file}");
        });
        api.AddButton("Show print UI", () => Core().ShowPrintUI());
        api.AddButtonAsync("Capture screenshot to PNG", async () =>
        {
            string file = Path.Combine(Path.GetTempPath(), "n2w-shot.png");
            using (var fs = File.Create(file)) await Core().CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
            api.Log($"screenshot {new FileInfo(file).Length} bytes -> {file}");
        });

        EventHandler<CoreWebView2DownloadStartingEventArgs>? onDownload = null;
        api.AddButton("Toggle: handle downloads (save to temp)", () =>
        {
            if (onDownload != null) { Core().DownloadStarting -= onDownload; onDownload = null; api.Log("download handler OFF (WebView2 shows its own UI)"); return; }
            onDownload = (_, e) =>
            {
                e.ResultFilePath = Path.Combine(Path.GetTempPath(), "n2w-" + Path.GetFileName(e.ResultFilePath));
                e.Handled = true;
                var op = e.DownloadOperation;
                api.Log($"download starting: {op.Uri} -> {e.ResultFilePath} ({op.MimeType})");
                op.StateChanged += (_, _) => api.Log($"download state {op.State}, {op.BytesReceived} bytes");
            };
            Core().DownloadStarting += onDownload;
            api.Log("download handler ON: click the 'download data.txt' link in the page");
        });

        EventHandler<CoreWebView2ScriptDialogOpeningEventArgs>? onDialog = null;
        api.AddButton("Toggle: custom JS dialogs", () =>
        {
            if (onDialog != null) { Core().ScriptDialogOpening -= onDialog; onDialog = null; Core().Settings.AreDefaultScriptDialogsEnabled = true; api.Log("custom dialogs OFF"); return; }
            Core().Settings.AreDefaultScriptDialogsEnabled = false;
            onDialog = (_, e) =>
            {
                api.Log($"JS dialog {e.Kind}: '{e.Message}' (default '{e.DefaultText}')");
                var deferral = e.GetDeferral();
                BeginInvoke(() =>
                {
                    var answer = MessageBox.Show(this, e.Message, "From the page (" + e.Kind + ")", e.Kind == CoreWebView2ScriptDialogKind.Alert ? MessageBoxButtons.OK : MessageBoxButtons.OKCancel);
                    if (answer == DialogResult.OK) { e.ResultText = e.DefaultText; e.Accept(); }
                    deferral.Complete();
                });
            };
            Core().ScriptDialogOpening += onDialog;
            api.Log("custom dialogs ON: now click alert / confirm / prompt in the page; WinForms message boxes should appear");
        });

        EventHandler<CoreWebView2ContextMenuRequestedEventArgs>? onMenu = null;
        api.AddButton("Toggle: custom context menu", () =>
        {
            if (onMenu != null) { Core().ContextMenuRequested -= onMenu; onMenu = null; api.Log("custom menu OFF"); return; }
            onMenu = (_, e) =>
            {
                var t = e.ContextMenuTarget;
                api.Log($"context menu at {e.Location}: kind={t.Kind} selection={(t.HasSelection ? t.SelectionText : "-")} link={(t.HasLinkUri ? t.LinkUri : "-")}");
                var item = Core().Environment.CreateContextMenuItem("N2W: log this click", null, CoreWebView2ContextMenuItemKind.Command);
                item.CustomItemSelected += (_, _) => api.Log("custom menu item chosen");
                e.MenuItems.Insert(0, item);
            };
            Core().ContextMenuRequested += onMenu;
            api.Log("custom menu ON: right-click inside the page; the first entry should be 'N2W: log this click'");
        });

        EventHandler<CoreWebView2PermissionRequestedEventArgs>? onPermission = null;
        api.AddButton("Toggle: handle permission requests (deny)", () =>
        {
            if (onPermission != null) { Core().PermissionRequested -= onPermission; onPermission = null; api.Log("permission handler OFF"); return; }
            onPermission = (_, e) => { api.Log($"permission {e.PermissionKind} requested by {e.Uri} -> Deny"); e.State = CoreWebView2PermissionState.Deny; };
            Core().PermissionRequested += onPermission;
            api.Log("permission handler ON: press 'Ask for location' next");
        });
        api.AddButton("Ask for location (JS)", () => _ = Core().ExecuteScriptAsync("navigator.geolocation.getCurrentPosition(function(){}, function(e){ document.title = 'geolocation: ' + e.message; }); 1"));

        api.AddButton("Frames page + log frames", () =>
        {
            EventHandler<CoreWebView2FrameCreatedEventArgs>? h = null;
            h = (_, e) => { var f = e.Frame; api.Log("frame created: " + f.Name); f.NavigationCompleted += (_, _) => api.Log("frame '" + f.Name + "' navigation completed"); };
            Core().FrameCreated += h;
            Core().Navigate("https://app.local/frames.html");
        });
        api.AddButton("Profile / audio / status info", () =>
        {
            var p = Core().Profile;
            api.Log($"profile '{p.ProfileName}' private={p.IsInPrivateModeEnabled} path={p.ProfilePath}");
            api.Log($"muted={Core().IsMuted} playingAudio={Core().IsDocumentPlayingAudio} statusBar='{Core().StatusBarText}' favicon='{Core().FaviconUri}'");
        });
        api.AddButton("Toggle mute", () => { Core().IsMuted = !Core().IsMuted; api.Log("muted = " + Core().IsMuted); });
    }
}
