using System.ComponentModel;
using System.Configuration;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms.VisualStyles;
using Microsoft.Web.WebView2.WinForms;
using WfTimer = System.Windows.Forms.Timer;

namespace Conformance;

// Self-testing WinForms conformance app for NativeAOT.
//   Conformance.exe --out results.txt [--shot gallery.png] [--only a,b] [--skip a,b]
// Every test logs "START name" before it runs, so a crash/hang still tells us which test caused it.

/// <summary>Thrown by a test when the machine cannot run it (missing printer, ...). Reported as SKIP, never as a failure.</summary>
public sealed class SkipTestException : Exception
{
    public SkipTestException(string reason) : base(reason) { }
}

public sealed class Person
{
    public string Name { get; set; } = "Ann";
    public int Age { get; set; } = 30;
}

public sealed class DemoSettings : ApplicationSettingsBase
{
    [UserScopedSetting, DefaultSettingValue("hello")]
    public string Greeting
    {
        get => (string)this[nameof(Greeting)];
        set => this[nameof(Greeting)] = value;
    }
}

internal static partial class Program
{
    [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private static StreamWriter _log = null!;
    private static string _current = "";
    private static Form _host = null!;
    private static int _pass, _fail, _skipped;

    [STAThread]
    private static int Main(string[] args)
    {
        string outPath = Arg(args, "--out") ?? "conformance.txt";
        string? shotPath = Arg(args, "--shot");
        var only = (Arg(args, "--only") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var skip = (Arg(args, "--skip") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);

        _log = new StreamWriter(outPath, append: false) { AutoFlush = true };
        _log.WriteLine("Native2WebForms conformance  " + DateTime.Now);

        var watchdog = new Thread(() =>
        {
            Thread.Sleep(240 * 1000);
            _log.WriteLine($"WATCHDOG: still inside '{_current}' after 240 seconds (hang)");
            Environment.Exit(3);
        }) { IsBackground = true };
        watchdog.Start();

        ApplicationConfiguration.Initialize();
        // The host never needs to be seen: transparent, off-screen, no taskbar entry.
        _host = new Form { Text = "Conformance host", Width = 1100, Height = 760, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000), Opacity = 0, ShowInTaskbar = false };

        _host.Shown += async (_, _) =>
        {
            foreach (var (name, test) in Tests())
            {
                if (only.Length > 0 && !only.Contains(name)) continue;
                if (skip.Contains(name)) continue;
                _current = name;
                _log.WriteLine("START " + name);
                try
                {
                    var running = test();
                    if (await Task.WhenAny(running, Task.Delay(40000)) != running) throw new TimeoutException("test did not finish within 40s");
                    await running;
                    _pass++;
                    _log.WriteLine("PASS  " + name);
                }
                catch (SkipTestException skipped)
                {
                    // the machine lacks something the test needs (for example the PDF printer): not a failure
                    _skipped++;
                    _log.WriteLine($"SKIP  {name}: {Oneline(skipped.Message)}");
                }
                catch (Exception ex)
                {
                    _fail++;
                    _log.WriteLine($"FAIL  {name}: {ex.GetType().Name}: {Oneline(ex.Message)}");
                    var inner = ex.InnerException;
                    if (inner != null) _log.WriteLine($"      inner: {inner.GetType().Name}: {Oneline(inner.Message)}");
                    foreach (var line in (ex.StackTrace ?? "").Split('\n').Take(12)) _log.WriteLine("      " + line.Trim());
                }
                Application.DoEvents();
            }

            string? previewPath = Arg(args, "--preview-shot");
            if (previewPath != null)
            {
                try
                {
                    using var dlg = new PrintPreviewDialog { Document = MakePrintDoc(), Width = 900, Height = 700, StartPosition = FormStartPosition.CenterScreen };
                    dlg.Show();
                    var until = DateTime.Now.AddSeconds(3);
                    while (DateTime.Now < until) { Application.DoEvents(); Thread.Sleep(30); }
                    using var bmp = new Bitmap(dlg.Width, dlg.Height);
                    dlg.DrawToBitmap(bmp, new Rectangle(Point.Empty, dlg.Size));
                    bmp.Save(previewPath, ImageFormat.Png);
                    _log.WriteLine("PREVIEW SHOT " + previewPath);
                    dlg.Close();
                }
                catch (Exception ex) { _log.WriteLine("PREVIEW SHOT FAILED: " + ex.GetType().Name + ": " + Oneline(ex.Message)); }
            }

            if (shotPath != null)
            {
                try { Gallery(shotPath); _log.WriteLine("SHOT  " + shotPath); }
                catch (Exception ex) { _log.WriteLine("SHOT FAILED: " + ex.GetType().Name + ": " + Oneline(ex.Message)); }
            }

            _log.WriteLine($"DONE  pass={_pass} fail={_fail} skip={_skipped}");
            Application.Exit();
        };

        Application.Run(_host);
        _log.Dispose();
        return _fail == 0 ? 0 : 1;
    }

    private static string? Arg(string[] a, string key)
    {
        int i = Array.IndexOf(a, key);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    private static string Oneline(string s) => s.Replace("\r", " ").Replace("\n", " ");

    // ------------------------------------------------------------------ test list

    private static IEnumerable<(string, Func<Task>)> Tests()
    {
        // ---- plain controls: create, parent, create handle, paint into a bitmap ----
        yield return Ctl<Button>("ctl.Button", c => c.Text = "Button");
        yield return Ctl<TextBox>("ctl.TextBox", c => c.Text = "text");
        yield return Ctl<TextBox>("ctl.TextBox.multiline", c => { c.Multiline = true; c.Text = "a\r\nb"; });
        yield return Ctl<Label>("ctl.Label", c => c.Text = "Label");
        yield return Ctl<LinkLabel>("ctl.LinkLabel", c => c.Text = "link");
        yield return Ctl<CheckBox>("ctl.CheckBox", c => c.Text = "check");
        yield return Ctl<RadioButton>("ctl.RadioButton", c => c.Text = "radio");
        yield return Ctl<GroupBox>("ctl.GroupBox", c => c.Text = "group");
        yield return Ctl<Panel>("ctl.Panel");
        yield return Ctl<ComboBox>("ctl.ComboBox", c => { c.Items.AddRange(new object[] { "a", "b" }); c.SelectedIndex = 0; });
        yield return Ctl<ListBox>("ctl.ListBox", c => c.Items.AddRange(new object[] { "a", "b" }));
        yield return Ctl<CheckedListBox>("ctl.CheckedListBox", c => c.Items.Add("x", true));
        yield return Ctl<ListView>("ctl.ListView", c =>
        {
            c.View = View.Details;
            c.Columns.Add("c1", 80);
            c.Items.Add(new ListViewItem(new[] { "row1" }));
        });
        yield return Ctl<TreeView>("ctl.TreeView", c => c.Nodes.Add("root").Nodes.Add("child"));
        yield return Ctl<TabControl>("ctl.TabControl", c => { c.TabPages.Add("one"); c.TabPages.Add("two"); });
        yield return Ctl<MenuStrip>("ctl.MenuStrip", c => c.Items.Add(new ToolStripMenuItem("File")));
        yield return Ctl<ToolStrip>("ctl.ToolStrip", c => c.Items.Add(new ToolStripButton("btn")));
        yield return Ctl<StatusStrip>("ctl.StatusStrip", c => c.Items.Add(new ToolStripStatusLabel("status")));
        yield return Ctl<RichTextBox>("ctl.RichTextBox", c => c.Rtf = @"{\rtf1\ansi Hello \b bold\b0 }");
        yield return Ctl<DateTimePicker>("ctl.DateTimePicker");
        yield return Ctl<MonthCalendar>("ctl.MonthCalendar");
        yield return Ctl<NumericUpDown>("ctl.NumericUpDown");
        yield return Ctl<DomainUpDown>("ctl.DomainUpDown", c => c.Items.Add("a"));
        yield return Ctl<ProgressBar>("ctl.ProgressBar", c => c.Value = 40);
        yield return Ctl<TrackBar>("ctl.TrackBar");
        yield return Ctl<HScrollBar>("ctl.HScrollBar");
        yield return Ctl<VScrollBar>("ctl.VScrollBar");
        yield return Ctl<MaskedTextBox>("ctl.MaskedTextBox", c => c.Mask = "000-000");
        yield return Ctl<SplitContainer>("ctl.SplitContainer");
        yield return Ctl<FlowLayoutPanel>("ctl.FlowLayoutPanel", c => c.Controls.Add(new Button { Text = "in flow" }));
        yield return Ctl<TableLayoutPanel>("ctl.TableLayoutPanel", c => { c.ColumnCount = 2; c.RowCount = 1; c.Controls.Add(new Label { Text = "cell" }, 0, 0); });
        yield return Ctl<PictureBox>("ctl.PictureBox", c => c.Image = MakeBitmap(Color.CornflowerBlue));
        yield return Ctl<DataGridView>("ctl.DataGridView.manual", c =>
        {
            c.Columns.Add("a", "A");
            c.Rows.Add("1");
        });
        yield return Ctl<WebView2>("ctl.WebView2.handleOnly");

        // ---- binding / reflection ----
        yield return T("bind.DataGridView.autoColumns", () =>
        {
            var grid = new DataGridView { AutoGenerateColumns = true, DataSource = new BindingList<Person> { new(), new() } };
            _host.Controls.Add(grid);
            grid.CreateControl();
            Application.DoEvents();
            int cols = grid.Columns.Count;
            int rows = grid.Rows.Count;
            object? first = rows > 0 ? grid.Rows[0].Cells[0].Value : null;
            _host.Controls.Remove(grid);
            if (cols != 2) throw new Exception($"expected 2 auto-generated columns, got {cols}");
            if (rows < 2 || !Equals(first, "Ann")) throw new Exception($"rows={rows}, first cell='{first}' (expected >=2 rows, 'Ann')");
        });
        yield return T("bind.TextBox.DataBindings", () =>
        {
            var tb = new TextBox();
            _host.Controls.Add(tb);
            tb.DataBindings.Add("Text", new Person { Name = "Bob" }, "Name");
            tb.CreateControl();
            string text = tb.Text;
            _host.Controls.Remove(tb);
            if (text != "Bob") throw new Exception($"binding produced '{text}'");
        });
        yield return T("bind.BindingSource", () =>
        {
            var bs = new BindingSource { DataSource = new List<Person> { new(), new() } };
            if (bs.Count != 2) throw new Exception("count " + bs.Count);
            _ = bs.Current;
        });
        yield return T("reflect.TypeDescriptor.properties", () =>
        {
            var props = TypeDescriptor.GetProperties(typeof(Person));
            if (props.Count != 2) throw new Exception("found " + props.Count + " properties");
        });
        yield return T("reflect.TypeConverters", () =>
        {
            var c = (Color)TypeDescriptor.GetConverter(typeof(Color)).ConvertFromInvariantString("Red")!;
            var p = (Point)TypeDescriptor.GetConverter(typeof(Point)).ConvertFromInvariantString("3, 4")!;
            if (c.R != 255 || p.X != 3) throw new Exception("converter results wrong");
        });
        yield return T("ctl.PropertyGrid", () =>
        {
            var pg = new PropertyGrid { SelectedObject = new Button { Text = "x" } };
            _host.Controls.Add(pg);
            pg.CreateControl();
            Application.DoEvents();
            pg.Refresh();
            _host.Controls.Remove(pg);
        });
        yield return T("settings.ApplicationSettingsBase", () =>
        {
            var s = new DemoSettings();
            if (s.Greeting != "hello") throw new Exception("default was '" + s.Greeting + "'");
        });

        // ---- COM-ish: clipboard, drag/drop, accessibility ----
        yield return T("clipboard.text", () =>
        {
            Clipboard.SetText("n2w-test");
            string got = Clipboard.GetText();
            if (got != "n2w-test") throw new Exception("got '" + got + "'");
        });
        yield return T("clipboard.dataobject", () =>
        {
            Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText, "dobj"), true);
            if (!Clipboard.ContainsText()) throw new Exception("ContainsText false");
        });
        yield return T("clipboard.image", () =>
        {
            using var bmp = MakeBitmap(Color.Red);
            Clipboard.SetImage(bmp);
            using var back = Clipboard.GetImage();
            if (back == null) throw new Exception("GetImage returned null");
        });
        yield return T("dragdrop.AllowDrop.registersOLE", () =>
        {
            var p = new Panel { AllowDrop = true };
            _host.Controls.Add(p);
            p.CreateControl();
            Application.DoEvents();
            _host.Controls.Remove(p);
        });
        yield return T("a11y.AccessibilityObject", () =>
        {
            var b = new Button { Text = "acc" };
            _host.Controls.Add(b);
            b.CreateControl();
            var ao = b.AccessibilityObject!;
            _ = ao.Name; _ = ao.Role; _ = ao.Bounds; _ = ao.GetChildCount();
            _host.Controls.Remove(b);
        });

        // ---- dialogs (auto-closed with WM_CLOSE) ----
        yield return Dlg("dialog.MessageBox", () => MessageBox.Show(_host, "auto-closing", "test", MessageBoxButtons.OKCancel));
        yield return Dlg("dialog.OpenFileDialog", () => new OpenFileDialog().ShowDialog(_host));
        yield return Dlg("dialog.SaveFileDialog", () => new SaveFileDialog().ShowDialog(_host));
        yield return Dlg("dialog.FolderBrowserDialog", () => new FolderBrowserDialog().ShowDialog(_host));
        yield return Dlg("dialog.ColorDialog", () => new ColorDialog().ShowDialog(_host));
        yield return Dlg("dialog.FontDialog", () => new FontDialog().ShowDialog(_host));
        yield return Dlg("dialog.PageSetupDialog", () => new PageSetupDialog { PageSettings = new PageSettings() }.ShowDialog(_host));
        yield return Dlg("dialog.ShowDialog.Form", () =>
        {
            using var f = new Form { Text = "modal child", Width = 300, Height = 200, StartPosition = FormStartPosition.CenterParent };
            return f.ShowDialog(_host);
        });

        // ---- printing ----
        yield return T("print.PrinterSettings", () =>
        {
            _ = PrinterSettings.InstalledPrinters.Count;
            var pd = new PrintDocument();
            _ = pd.DefaultPageSettings.PaperSize;
        });

        yield return Dlg("print.PrintPreviewDialog", () =>
        {
            using var dlg = new PrintPreviewDialog { Document = MakePrintDoc(), Width = 800, Height = 600 };
            return dlg.ShowDialog(_host);
        });
        yield return Dlg("print.PrintDialog.classic", () =>
        {
            using var dlg = new PrintDialog { Document = MakePrintDoc(), UseEXDialog = false };
            return dlg.ShowDialog(_host);
        });
        yield return Dlg("print.toPdfFile", () =>
        {
            string pdf = Path.Combine(Path.GetTempPath(), "n2w-conformance.pdf");
            if (File.Exists(pdf)) File.Delete(pdf);
            var pd = MakePrintDoc();
            pd.PrinterSettings.PrinterName = "Microsoft Print to PDF";
            if (!pd.PrinterSettings.IsValid) throw new SkipTestException("the 'Microsoft Print to PDF' printer is not installed on this machine");
            pd.PrinterSettings.PrintToFile = true;
            pd.PrinterSettings.PrintFileName = pdf;
            pd.Print();
            if (!File.Exists(pdf) || new FileInfo(pdf).Length == 0) throw new Exception("no PDF produced");
            return null;
        });

        yield return T("designer.ApplyResources.texts", () =>
        {
            // PrintPreviewDialog sets its button/label texts from resources by property name; if those lookups are
            // stripped the texts silently come out empty (this is what a designer-made form would also suffer).
            using var dlg = new PrintPreviewDialog { Document = MakePrintDoc() };
            var items = dlg.Controls.OfType<ToolStrip>().SelectMany(t => t.Items.Cast<ToolStripItem>()).ToList();
            var labelled = items.Count(i => (i is ToolStripButton || i is ToolStripLabel) && !string.IsNullOrEmpty(i.Text));
            if (labelled == 0) throw new Exception($"no toolbar item got its text from resources ({items.Count} items)");
            if (string.IsNullOrEmpty(dlg.Text)) throw new Exception("form Text empty");
        });

        // ---- DataGridView internals that WinForms creates by type name (no mouse needed) ----
        yield return T("dgv.headerCells.reflection", () =>
        {
            var grid = new DataGridView { AutoGenerateColumns = false, DataSource = new BindingList<Person> { new(), new() } };
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Name" });
            grid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = "Age" });
            grid.Columns.Add(new DataGridViewComboBoxColumn());
            grid.Columns.Add(new DataGridViewButtonColumn());
            grid.Columns.Add(new DataGridViewLinkColumn());
            grid.Columns.Add(new DataGridViewImageColumn());
            _host.Controls.Add(grid);
            grid.CreateControl();
            Application.DoEvents();
            _ = grid.TopLeftHeaderCell;
            _ = grid.Rows[0].HeaderCell;
            foreach (DataGridViewColumn c in grid.Columns) _ = c.HeaderCell;
            _ = grid.Rows.SharedRow(0);
            _host.Controls.Remove(grid);
        });
        yield return T("dgv.rowClone.unbound", () =>
        {
            var grid = new DataGridView();
            grid.Columns.Add("a", "A");
            grid.Columns.Add(new DataGridViewCheckBoxColumn());
            grid.Columns.Add(new DataGridViewComboBoxColumn());
            _host.Controls.Add(grid);
            grid.CreateControl();
            grid.Rows.Add("x", true, null);
            grid.Rows.Add();
            var clone = (DataGridViewColumn)grid.Columns[0].Clone();
            _ = clone;
            _host.Controls.Remove(grid);
        });
        yield return T("dgv.edit.controls", () =>
        {
            var grid = new DataGridView { AllowUserToAddRows = false };
            grid.Columns.Add("a", "A");
            grid.Columns.Add(new DataGridViewComboBoxColumn { DataSource = new[] { "x", "y" } });
            grid.Rows.Add("one", "x");
            _host.Controls.Add(grid);
            _host.Show();
            grid.CreateControl();
            Application.DoEvents();
            grid.CurrentCell = grid[0, 0];
            if (!grid.BeginEdit(true)) throw new Exception("BeginEdit(text) returned false");
            grid.EndEdit();
            grid.CurrentCell = grid[1, 0];
            if (!grid.BeginEdit(true)) throw new Exception("BeginEdit(combo) returned false");
            grid.EndEdit();
            _host.Controls.Remove(grid);
        });

        // ---- images / resources / GDI ----
        yield return T("gdi.ImageList", () =>
        {
            var il = new ImageList { ImageSize = new Size(16, 16) };
            il.Images.Add(MakeBitmap(Color.Green));
            il.Images.Add(MakeBitmap(Color.Orange));
            var lv = new ListView { SmallImageList = il, View = View.Details };
            lv.Columns.Add("c");
            lv.Items.Add(new ListViewItem("x", 1));
            _host.Controls.Add(lv);
            lv.CreateControl();
            _host.Controls.Remove(lv);
            if (il.Images.Count != 2) throw new Exception("image count " + il.Images.Count);
        });
        yield return T("gdi.PngRoundTrip", () =>
        {
            using var bmp = MakeBitmap(Color.Purple);
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            ms.Position = 0;
            using var back = Image.FromStream(ms);
            if (back.Width != bmp.Width) throw new Exception("size mismatch");
        });
        yield return T("gdi.Icons.Cursors", () =>
        {
            using var bmp = SystemIcons.Application.ToBitmap();
            _ = Cursors.Hand.Handle;
            using var ico = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        });
        yield return T("gdi.TextRenderer.Fonts", () =>
        {
            using var f = new Font("Segoe UI", 12);
            var s = TextRenderer.MeasureText("hello", f);
            if (s.Width <= 0) throw new Exception("measure returned 0");
            if (FontFamily.Families.Length == 0) throw new Exception("no font families");
        });
        yield return T("theme.VisualStyleRenderer", () =>
        {
            if (!VisualStyleRenderer.IsSupported) throw new Exception("visual styles not supported");
            _ = new VisualStyleRenderer(VisualStyleElement.Button.PushButton.Normal);
        });

        // ---- shell / environment ----
        yield return T("app.Info", () =>
        {
            _ = Application.ProductName; _ = Application.ProductVersion; _ = Application.CompanyName;
            _ = Application.ExecutablePath; _ = Application.StartupPath;
        });
        yield return T("app.UserAppDataPath", () => _ = Application.UserAppDataPath);
        yield return T("sys.Screen.SystemInformation", () =>
        {
            if (Screen.AllScreens.Length == 0) throw new Exception("no screens");
            _ = SystemInformation.VirtualScreen;
        });
        yield return T("ui.NotifyIcon", () =>
        {
            using var ni = new NotifyIcon { Icon = SystemIcons.Application, Text = "n2w", Visible = true };
            ni.Visible = false;
        });
        yield return T("ui.ToolTip.ContextMenu", () =>
        {
            var b = new Button();
            _host.Controls.Add(b);
            new ToolTip().SetToolTip(b, "tip");
            b.ContextMenuStrip = new ContextMenuStrip();
            b.ContextMenuStrip.Items.Add("item");
            b.CreateControl();
            _host.Controls.Remove(b);
        });
        yield return T("ui.MDI", () =>
        {
            using var parent = new Form { IsMdiContainer = true, Width = 400, Height = 300 };
            parent.Show();
            var child = new Form { MdiParent = parent, Text = "child" };
            child.Show();
            Application.DoEvents();
            if (parent.MdiChildren.Length != 1) throw new Exception("MDI child count wrong");
        });

        foreach (var web in WebTests()) yield return web;

        // ---- async / threading ----
        yield return new("thread.Control.Invoke", async () =>
        {
            int r = await Task.Run(() => (int)_host.Invoke(new Func<int, int>(x => x + 1), 41));
            if (r != 42) throw new Exception("got " + r);
        });
        yield return new("thread.Timer.BackgroundWorker", async () =>
        {
            var tcs = new TaskCompletionSource();
            var t = new WfTimer { Interval = 30 };
            t.Tick += (_, _) => { t.Stop(); tcs.TrySetResult(); };
            t.Start();
            await tcs.Task;

            var done = new TaskCompletionSource<int>();
            var bw = new BackgroundWorker();
            bw.DoWork += (_, e) => e.Result = 7;
            bw.RunWorkerCompleted += (_, e) => done.TrySetResult((int)e.Result!);
            bw.RunWorkerAsync();
            if (await done.Task != 7) throw new Exception("worker result wrong");
        });
        yield return T("culture.Switch", () =>
        {
            var old = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = new CultureInfo("de-DE");
            var b = new Button { Text = "x" };
            _host.Controls.Add(b);
            b.CreateControl();
            _host.Controls.Remove(b);
            CultureInfo.CurrentUICulture = old;
        });
        yield return T("reflect.Assembly.Location", () =>
        {
            _ = typeof(Program).Assembly.Location;
            _ = typeof(Program).Assembly.GetName().Version;
        });
    }

    // ------------------------------------------------------------------ helpers

    private static (string, Func<Task>) T(string name, Action a) => (name, () => { a(); return Task.CompletedTask; });

    private static (string, Func<Task>) Ctl<TC>(string name, Action<TC>? setup = null) where TC : Control, new() =>
        T(name, () =>
        {
            var c = new TC();
            setup?.Invoke(c);
            if (c.Width < 20) c.Size = new Size(220, 60);
            _host.Controls.Add(c);
            c.CreateControl();
            Application.DoEvents();
            if (!c.IsHandleCreated) throw new Exception("handle not created");
            using var bmp = new Bitmap(Math.Max(1, c.Width), Math.Max(1, c.Height));
            c.DrawToBitmap(bmp, new Rectangle(Point.Empty, c.Size));
            _host.Controls.Remove(c);
            c.Dispose();
        });

    /// <summary>Shows a modal dialog and closes it from a timer with WM_CLOSE. Any exception while showing = FAIL.</summary>
    private static (string, Func<Task>) Dlg(string name, Func<object?> show) =>
        T(name, () =>
        {
            var t = new WfTimer { Interval = 900 };
            int ticks = 0;
            t.Tick += (_, _) =>
            {
                IntPtr h = GetActiveWindow();
                if (h != IntPtr.Zero && h != _host.Handle) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); t.Stop(); }
                else if (++ticks > 12) t.Stop();
            };
            t.Start();
            try { show(); }
            finally { t.Stop(); t.Dispose(); }
        });

    private static PrintDocument MakePrintDoc()
    {
        var pd = new PrintDocument { DocumentName = "Native2WebForms conformance" };
        pd.PrintPage += (_, e) =>
        {
            using var f = new Font("Segoe UI", 18);
            e.Graphics!.DrawString("Native2WebForms print test", f, Brushes.Black, e.MarginBounds.Left, e.MarginBounds.Top);
            e.Graphics.DrawRectangle(Pens.Black, e.MarginBounds);
            e.HasMorePages = false;
        };
        return pd;
    }

    private static Bitmap MakeBitmap(Color c)
    {
        var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.Clear(c);
        g.DrawRectangle(Pens.White, 2, 2, 27, 27);
        return bmp;
    }

    private static void Gallery(string path)
    {
        var page = new Form { Width = 900, Height = 560, StartPosition = FormStartPosition.CenterScreen, Text = "gallery" };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8), AutoScroll = true };
        page.Controls.Add(flow);
        flow.Controls.Add(new Button { Text = "Button", Width = 90 });
        flow.Controls.Add(new TextBox { Text = "TextBox", Width = 120 });
        flow.Controls.Add(new CheckBox { Text = "CheckBox", Checked = true });
        flow.Controls.Add(new ComboBox { Width = 120, DataSource = new[] { "ComboBox", "b" } });
        flow.Controls.Add(new NumericUpDown { Width = 80, Value = 5 });
        flow.Controls.Add(new ProgressBar { Width = 150, Value = 60 });
        flow.Controls.Add(new DateTimePicker { Width = 140 });
        var lv = new ListView { View = View.Details, Width = 250, Height = 100 };
        lv.Columns.Add("Name", 120); lv.Columns.Add("Age", 80);
        lv.Items.Add(new ListViewItem(new[] { "Ann", "30" }));
        flow.Controls.Add(lv);
        var tv = new TreeView { Width = 160, Height = 100 };
        tv.Nodes.Add("root").Nodes.Add("child"); tv.ExpandAll();
        flow.Controls.Add(tv);
        var grid = new DataGridView { Width = 300, Height = 110, AutoGenerateColumns = true, DataSource = new BindingList<Person> { new(), new() } };
        flow.Controls.Add(grid);
        var tabs = new TabControl { Width = 260, Height = 100 };
        tabs.TabPages.Add("Tab one"); tabs.TabPages.Add("Tab two");
        flow.Controls.Add(tabs);
        flow.Controls.Add(new RichTextBox { Width = 220, Height = 80, Rtf = @"{\rtf1\ansi Rich \b text\b0 }" });
        flow.Controls.Add(new PictureBox { Width = 40, Height = 40, Image = MakeBitmap(Color.SeaGreen) });
        page.Show();
        Application.DoEvents();
        using var bmp = new Bitmap(page.Width, page.Height);
        page.DrawToBitmap(bmp, new Rectangle(Point.Empty, page.Size));
        bmp.Save(path, ImageFormat.Png);
        page.Close();
    }
}
