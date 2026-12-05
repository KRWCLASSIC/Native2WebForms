using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Hello;

internal static class Program
{
    private const string Page = """
        <!doctype html>
        <html>
        <head><meta charset="utf-8"><title>Native2WebForms</title>
        <style>body{font:16px Segoe UI;margin:24px;background:#1e1e2e;color:#cdd6f4}button{font:inherit;padding:6px 14px}</style>
        </head>
        <body>
          <h2>Hello from WebView2 inside a NativeAOT WinForms exe</h2>
          <p id="log">waiting...</p>
          <button onclick="window.chrome.webview.postMessage('ping from page')">Send message to C#</button>
          <script>
            window.chrome.webview.addEventListener('message', e => {
              document.getElementById('log').textContent = 'C# said: ' + e.data;
            });
          </script>
        </body>
        </html>
        """;

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var form = new Form
        {
            Text = "Native2WebForms - Hello",
            Width = 1000,
            Height = 700,
            StartPosition = FormStartPosition.CenterScreen,
        };

        var web = new WebView2 { Dock = DockStyle.Fill };
        var bar = new Panel { Dock = DockStyle.Top, Height = 40 };
        var button = new Button { Text = "Post message to page", Dock = DockStyle.Left, Width = 180 };
        var status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Text = "starting WebView2..." };
        bar.Controls.Add(status);
        bar.Controls.Add(button);

        form.Controls.Add(web);
        form.Controls.Add(bar);

        button.Click += (_, _) => web.CoreWebView2?.PostWebMessageAsString("hello from a WinForms Button");

        web.CoreWebView2InitializationCompleted += (_, e) =>
        {
            if (!e.IsSuccess)
            {
                MessageBox.Show(e.InitializationException?.ToString(), "WebView2 init failed");
                return;
            }
            web.CoreWebView2!.WebMessageReceived += (_, m) => status.Text = "page said: " + m.TryGetWebMessageAsString();
            web.NavigateToString(Page);
            status.Text = "WebView2 " + web.CoreWebView2.Environment.BrowserVersionString;
        };

        form.Shown += async (_, _) => await web.EnsureCoreWebView2Async();

        Application.Run(form);
    }
}
