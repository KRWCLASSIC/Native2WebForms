using System.Text;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Conformance;

// Real WebView2 behaviour tests: one shared WebView2 on the (invisible) host form, served by C# via https://app.local/.
internal static partial class Program
{
    private static WebView2? _wv;
    private static Form? _wvHost;

    private static async Task<CoreWebView2> Core()
    {
        if (_wv == null)
        {
            // A WebView on a hidden/off-screen window is "not visible" to Chromium: dialogs are suppressed and captures are blank.
            // So the web tests get a small on-screen window that is essentially transparent (2% opacity, no taskbar entry).
            _wvHost = new Form
            {
                FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                Location = new Point(20, 20), Size = new Size(320, 240), Opacity = 0.02,
            };
            _wvHost.Show();
            _wv = new WebView2 { Dock = DockStyle.Fill };
            _wvHost.Controls.Add(_wv);
            // Other windows covering the test window would make Chromium treat the page as hidden; switch that tracking off.
            var env = await CoreWebView2Environment.CreateAsync(null, null,
                new CoreWebView2EnvironmentOptions("--disable-features=CalculateNativeWinOcclusion"));
            await _wv.EnsureCoreWebView2Async(env);
            var core = _wv.CoreWebView2!;
            core.AddWebResourceRequestedFilter("https://app.local/*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (_, a) =>
            {
                string path = new Uri(a.Request.Uri).AbsolutePath;
                string method = a.Request.Method;
                string body = "";
                string mime = "text/html; charset=utf-8";
                string extra = "";
                switch (path)
                {
                    case "/":
                        body = "<html><head><title>t</title></head><body>hello</body></html>";
                        break;
                    case "/echo":
                        string posted = a.Request.Content == null ? "" : new StreamReader(a.Request.Content).ReadToEnd();
                        body = $"<html><body>{method}|{posted}</body></html>";
                        break;
                    case "/download":
                        body = "downloaded-content";
                        mime = "application/octet-stream";
                        extra = "\r\nContent-Disposition: attachment; filename=\"n2w.txt\"";
                        break;
                    case "/frame":
                        body = "<html><body><iframe name=\"f1\" srcdoc=\"&lt;p id=x&gt;frame&lt;/p&gt;\"></iframe></body></html>";
                        break;
                    default:
                        body = "not found";
                        break;
                }
                a.Response = core.Environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(body)), path.Length > 0 && body != "not found" ? 200 : 404, "OK", "Content-Type: " + mime + extra);
            };
        }
        return _wv.CoreWebView2!;
    }

    private static async Task Nav(CoreWebView2 c, string url)
    {
        var tcs = new TaskCompletionSource();
        void H(object? s, CoreWebView2NavigationCompletedEventArgs e) { c.NavigationCompleted -= H; tcs.TrySetResult(); }
        c.NavigationCompleted += H;
        c.Navigate(url);
        await tcs.Task;
    }

    private static async Task<T> Within<T>(Task<T> task, int seconds, string what)
    {
        if (await Task.WhenAny(task, Task.Delay(seconds * 1000)) != task) throw new TimeoutException(what + " did not happen within " + seconds + "s");
        return await task;
    }

    private static IEnumerable<(string, Func<Task>)> WebTests()
    {
        yield return ("webview2.init", async () =>
        {
            var c = await Core();
            if (string.IsNullOrEmpty(c.Environment.BrowserVersionString)) throw new Exception("no browser version");
            if (string.IsNullOrEmpty(c.Environment.UserDataFolder)) throw new Exception("no user data folder");
        });

        yield return ("webview2.script.title", async () =>
        {
            var c = await Core();
            await Nav(c, "https://app.local/");
            string t = await c.ExecuteScriptAsync("document.title");
            if (t != "\"t\"") throw new Exception("title json was " + t);
        });

        yield return ("webview2.cookies", async () =>
        {
            var c = await Core();
            await Nav(c, "https://app.local/");
            var cm = c.CookieManager;
            var cookie = cm.CreateCookie("n2w", "v1", "app.local", "/");
            cm.AddOrUpdateCookie(cookie);
            var list = await cm.GetCookiesAsync("https://app.local/");
            if (!list.Any(x => x.Name == "n2w" && x.Value == "v1")) throw new Exception("cookie not found after add (" + list.Count + " cookies)");
            cm.DeleteCookies("n2w", "https://app.local/");
            // deletion completes asynchronously in the browser process: poll briefly
            for (int i = 0; i < 20; i++)
            {
                list = await cm.GetCookiesAsync("https://app.local/");
                if (!list.Any(x => x.Name == "n2w")) return;
                await Task.Delay(100);
            }
            throw new Exception("cookie still present 2s after delete");
        });

        yield return ("webview2.printToPdf", async () =>
        {
            var c = await Core();
            await Nav(c, "https://app.local/");
            var settings = c.Environment.CreatePrintSettings();
            settings.Orientation = CoreWebView2PrintOrientation.Landscape;
            settings.ShouldPrintBackgrounds = true;
            string pdf = Path.Combine(Path.GetTempPath(), "n2w-wv2.pdf");
            if (File.Exists(pdf)) File.Delete(pdf);
            if (!await Within(c.PrintToPdfAsync(pdf, settings), 20, "PrintToPdf")) throw new Exception("PrintToPdf returned false");
            if (!File.Exists(pdf) || new FileInfo(pdf).Length < 500) throw new Exception("PDF missing or too small");
            using var s = await Within(c.PrintToPdfStreamAsync(), 20, "PrintToPdfStream");
            var head = new byte[4]; s.ReadExactly(head);
            if (Encoding.ASCII.GetString(head) != "%PDF") throw new Exception("stream is not a PDF");
            File.Delete(pdf);
        });

        yield return ("webview2.download", async () =>
        {
            var c = await Core();
            string target = Path.Combine(Path.GetTempPath(), "n2w-download.txt");
            if (File.Exists(target)) File.Delete(target);
            var finished = new TaskCompletionSource<CoreWebView2DownloadState>();
            EventHandler<CoreWebView2DownloadStartingEventArgs> h = (_, a) =>
            {
                a.ResultFilePath = target;
                a.Handled = true;
                var op = a.DownloadOperation;
                op.StateChanged += (_, _) =>
                {
                    if (op.State != CoreWebView2DownloadState.InProgress) finished.TrySetResult(op.State);
                };
            };
            c.DownloadStarting += h;
            try
            {
                c.Navigate("https://app.local/download");
                var state = await Within(finished.Task, 20, "download completion");
                if (state != CoreWebView2DownloadState.Completed) throw new Exception("download ended as " + state);
            }
            finally { c.DownloadStarting -= h; }
            string got = File.ReadAllText(target);
            File.Delete(target);
            if (got != "downloaded-content") throw new Exception("file content was '" + got + "'");
        });

        yield return ("webview2.frames", async () =>
        {
            var c = await Core();
            var created = new TaskCompletionSource<CoreWebView2Frame>();
            EventHandler<CoreWebView2FrameCreatedEventArgs> h = (_, a) => created.TrySetResult(a.Frame);
            c.FrameCreated += h;
            try
            {
                await Nav(c, "https://app.local/frame");
                var frame = await Within(created.Task, 15, "FrameCreated");
                if (frame.Name != "f1") throw new Exception("frame name '" + frame.Name + "'");
                string txt = await Within(frame.ExecuteScriptAsync("document.getElementById('x').textContent"), 15, "frame script");
                if (txt != "\"frame\"") throw new Exception("frame text " + txt);
            }
            finally { c.FrameCreated -= h; }
        });

        yield return ("webview2.devtoolsEvent", async () =>
        {
            var c = await Core();
            var fired = new TaskCompletionSource<string>();
            var recv = c.GetDevToolsProtocolEventReceiver("Page.loadEventFired");
            EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> h = (_, a) => fired.TrySetResult(a.ParameterObjectAsJson);
            recv.DevToolsProtocolEventReceived += h;
            try
            {
                await c.CallDevToolsProtocolMethodAsync("Page.enable", "{}");
                c.Navigate("https://app.local/?devtools");
                string json = await Within(fired.Task, 15, "Page.loadEventFired");
                if (!json.Contains("timestamp")) throw new Exception("unexpected event payload " + json);
            }
            finally { recv.DevToolsProtocolEventReceived -= h; }
        });

        yield return ("webview2.postRequest", async () =>
        {
            var c = await Core();
            var req = c.Environment.CreateWebResourceRequest("https://app.local/echo", "POST",
                new MemoryStream(Encoding.UTF8.GetBytes("a=1&b=2")), "Content-Type: application/x-www-form-urlencoded");
            var done = new TaskCompletionSource();
            void H(object? s, CoreWebView2NavigationCompletedEventArgs e) { c.NavigationCompleted -= H; done.TrySetResult(); }
            c.NavigationCompleted += H;
            c.NavigateWithWebResourceRequest(req);
            await Within(done.Task.ContinueWith(_ => 0), 15, "POST navigation");
            string text = await c.ExecuteScriptAsync("document.body.textContent");
            if (!text.Contains("POST|a=1&b=2")) throw new Exception("echoed " + text);
        });

        yield return ("webview2.privateController", async () =>
        {
            var c = await Core();
            var opts = c.Environment.CreateCoreWebView2ControllerOptions();
            opts.IsInPrivateModeEnabled = true;
            var ctrl = await Within(c.Environment.CreateCoreWebView2ControllerAsync(_wvHost!.Handle, opts), 20, "private controller");
            try
            {
                if (!ctrl.CoreWebView2.Profile.IsInPrivateModeEnabled) throw new Exception("profile is not private");
            }
            finally { ctrl.Close(); }
        });

        yield return ("webview2.capturePreview", async () =>
        {
            var c = await Core();
            await Nav(c, "https://app.local/");
            using var ms = new MemoryStream();
            var capture = c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
            if (await Task.WhenAny(capture, Task.Delay(20000)) != capture) throw new TimeoutException("CapturePreview did not complete");
            await capture; // surfaces the HRESULT if the capture failed
            if (ms.Length < 100) throw new Exception("capture only " + ms.Length + " bytes");
        });

        yield return ("webview2.settings.profile.misc", async () =>
        {
            var c = await Core();
            var s = c.Settings;
            s.IsPasswordAutosaveEnabled = true; s.IsGeneralAutofillEnabled = false; s.IsPinchZoomEnabled = false; s.IsSwipeNavigationEnabled = false;
            if (!s.IsPasswordAutosaveEnabled || s.IsGeneralAutofillEnabled || s.IsPinchZoomEnabled) throw new Exception("settings did not round-trip");
            c.IsMuted = true;
            if (!c.IsMuted) throw new Exception("IsMuted did not stick");
            c.IsMuted = false;
            _ = c.StatusBarText; _ = c.FaviconUri; _ = c.IsDocumentPlayingAudio;
            var p = c.Profile;
            _ = p.ProfileName; _ = p.ProfilePath; _ = p.DefaultDownloadFolderPath; _ = p.PreferredColorScheme;
            if (p.IsInPrivateModeEnabled) throw new Exception("default profile reported private mode");
            _ = p.CookieManager;
            var item = c.Environment.CreateContextMenuItem("N2W item", null, CoreWebView2ContextMenuItemKind.Command);
            if (item.Label != "N2W item") throw new Exception("context menu item label '" + item.Label + "'");
            // subscribing and unsubscribing every lazily-created event must not throw
            EventHandler<CoreWebView2ContextMenuRequestedEventArgs> cm = (_, _) => { };
            EventHandler<CoreWebView2PermissionRequestedEventArgs> pr = (_, _) => { };
            EventHandler<CoreWebView2BasicAuthenticationRequestedEventArgs> ba = (_, _) => { };
            EventHandler<EventArgs> st = (_, _) => { };
            c.ContextMenuRequested += cm; c.ContextMenuRequested -= cm;
            c.PermissionRequested += pr; c.PermissionRequested -= pr;
            c.BasicAuthenticationRequested += ba; c.BasicAuthenticationRequested -= ba;
            c.StatusBarTextChanged += st; c.StatusBarTextChanged -= st;
            c.FaviconChanged += st; c.FaviconChanged -= st;
            c.IsMutedChanged += st; c.IsMutedChanged -= st;
            await Task.CompletedTask;
        });
    }
}
