using System.Text;

namespace Playground;

public sealed partial class MainForm
{
    private NotifyIcon? _tray;

    private void BuildWindows()
    {
        var pg = Page("Windows / DPI");

        // ---- MDI ----
        var mdi = Add(pg, "mdi", "MDI parent with child windows",
            "Opens an MDI window. Use 'New child' several times, then Window > Cascade / Tile, and check the Window menu lists the children.");
        mdi.AddButton("Open MDI window", () =>
        {
            var parent = new Form { IsMdiContainer = true, Text = "MDI parent", Width = 760, Height = 520 };
            var ms = new MenuStrip();
            var win = new ToolStripMenuItem("Window");
            int n = 0;
            win.DropDownItems.Add("New child", null, (_, _) =>
            {
                var child = new Form { MdiParent = parent, Text = "Child " + (++n) };
                child.Controls.Add(new TextBox { Multiline = true, Dock = DockStyle.Fill, Text = "child " + n });
                child.Show();
            });
            win.DropDownItems.Add("Cascade", null, (_, _) => parent.LayoutMdi(MdiLayout.Cascade));
            win.DropDownItems.Add("Tile vertical", null, (_, _) => parent.LayoutMdi(MdiLayout.TileVertical));
            ms.Items.Add(win);
            ms.MdiWindowListItem = win;
            parent.MainMenuStrip = ms;
            parent.Controls.Add(ms);
            parent.Show(this);
            mdi.Log("MDI window opened");
        });

        // ---- window styles ----
        var styles = Add(pg, "winstyle", "Window styles",
            "Each button opens a small window. Check it looks as described, then close it with its own button.");
        void Demo(string text, Action<Form> configure)
        {
            var f = new Form { Width = 320, Height = 160, StartPosition = FormStartPosition.CenterScreen, Text = text };
            var close = new Button { Text = "Close me", Dock = DockStyle.Fill };
            close.Click += (_, _) => f.Close();
            f.Controls.Add(close);
            configure(f);
            f.Show(this);
        }
        styles.AddButton("Borderless", () => Demo("borderless", f => f.FormBorderStyle = FormBorderStyle.None));
        styles.AddButton("70% opacity", () => Demo("opacity", f => f.Opacity = 0.7));
        styles.AddButton("Always on top", () => Demo("topmost", f => f.TopMost = true));
        styles.AddButton("Tool window", () => Demo("tool", f => f.FormBorderStyle = FormBorderStyle.SizableToolWindow));
        styles.AddButton("No taskbar entry", () => Demo("no taskbar", f => f.ShowInTaskbar = false));
        styles.AddButton("Maximize this window", () => WindowState = FormWindowState.Maximized);
        styles.AddButton("Restore this window", () => WindowState = FormWindowState.Normal);

        // ---- tray icon ----
        var tray = Add(pg, "tray", "System tray icon + balloon",
            "Show the icon (look near the clock), right-click it for a menu, click it, then try the balloon notification.");
        tray.AddButton("Show tray icon", () =>
        {
            if (_tray != null) return;
            var menu = new ContextMenuStrip();
            menu.Items.Add("Tray item", null, (_, _) => tray.Log("tray menu item clicked"));
            _tray = new NotifyIcon { Icon = SystemIcons.Information, Text = "Native2WebForms", Visible = true, ContextMenuStrip = menu };
            _tray.MouseClick += (_, e) => tray.Log("tray click " + e.Button);
            tray.Log("tray icon visible");
        });
        tray.AddButton("Balloon", () => _tray?.ShowBalloonTip(3000, "Native2WebForms", "Balloon notification works", ToolTipIcon.Info));
        tray.AddButton("Hide tray icon", () => { _tray?.Dispose(); _tray = null; tray.Log("tray icon removed"); });

        // ---- DPI / monitors ----
        var dpi = Add(pg, "dpi", "DPI and monitors",
            "Press the button, then drag this window to another monitor or change Windows display scaling (Settings > Display) and press again. Text should stay sharp and layout intact. DPI changes are logged automatically.");
        dpi.AddButton("Show DPI / monitors", () =>
        {
            dpi.Log($"window DPI {DeviceDpi}  AutoScaleFactor {AutoScaleFactor}");
            foreach (var s in Screen.AllScreens)
                dpi.Log($"monitor {s.DeviceName} bounds {s.Bounds} primary={s.Primary}");
        });
        DpiChanged += (_, e) => dpi.Log($"DpiChanged {e.DeviceDpiOld} -> {e.DeviceDpiNew}");
    }
}
