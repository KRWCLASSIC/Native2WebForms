using System.Collections;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Playground;

public sealed class Person
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
    public bool Active { get; set; }
    public string Role { get; set; } = "User";
}

public sealed class GradientPanel : Panel
{
    private float _phase;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };

    public GradientPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        _timer.Tick += (_, _) => { _phase = (_phase + 0.01f) % 1f; Invalidate(); };
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (var br = new LinearGradientBrush(ClientRectangle, Color.MidnightBlue, Color.Teal, LinearGradientMode.Horizontal))
            g.FillRectangle(br, ClientRectangle);
        float x = _phase * Width;
        using (var circle = new SolidBrush(Color.FromArgb(200, Color.Gold)))
            g.FillEllipse(circle, x - 20, Height / 2f - 20, 40, 40);
        using var f = new Font("Segoe UI", 12, FontStyle.Bold);
        g.DrawString("Custom OnPaint + double buffering (should animate smoothly, no flicker)", f, Brushes.White, 10, 8);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

public sealed partial class MainForm
{
    private sealed class ColumnSorter : IComparer
    {
        public int Column; public bool Ascending = true;
        public int Compare(object? x, object? y)
        {
            int r = string.Compare(((ListViewItem)x!).SubItems[Column].Text, ((ListViewItem)y!).SubItems[Column].Text, StringComparison.CurrentCultureIgnoreCase);
            return Ascending ? r : -r;
        }
    }

    private void BuildControls()
    {
        var pg = Page("Controls");

        // ---- DataGridView, editable and bound ----
        var dgv = Add(pg, "dgv", "DataGridView: editing + data binding",
            "Edit cells (type, tick the checkbox, change the Role combo), add and delete rows, then press 'Dump data' and check the log matches what you see.");
        var people = new BindingList<Person>
        {
            new() { Name = "Ann", Age = 30, Active = true, Role = "Admin" },
            new() { Name = "Bob", Age = 41, Active = false, Role = "User" },
        };
        var grid = new DataGridView { Width = 720, Height = 150, AutoGenerateColumns = false, DataSource = people, AllowUserToAddRows = true };
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Person.Name), HeaderText = "Name", Width = 150 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Person.Age), HeaderText = "Age", Width = 70 });
        grid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = nameof(Person.Active), HeaderText = "Active", Width = 60 });
        grid.Columns.Add(new DataGridViewComboBoxColumn { DataPropertyName = nameof(Person.Role), HeaderText = "Role", DataSource = new[] { "User", "Admin", "Guest" }, Width = 110 });
        dgv.AddControl(grid);
        dgv.AddButton("Dump data", () => { foreach (var p in people) dgv.Log($"{p.Name} | {p.Age} | {p.Active} | {p.Role}"); });
        dgv.AddButton("Add row (code)", () => people.Add(new Person { Name = "New", Age = 1 }));

        // ---- ListView ----
        var lv = Add(pg, "listview", "ListView: views, groups, icons, sorting, label edit",
            "Switch views, click a column header to sort (click again to reverse), select a row and press F2 to rename.");
        var il = new ImageList { ImageSize = new Size(32, 32) };
        il.Images.Add(MakeBitmap(Color.SeaGreen, 32));
        il.Images.Add(MakeBitmap(Color.Orange, 32));
        var list = new ListView { Width = 720, Height = 150, View = View.Details, LargeImageList = il, SmallImageList = il, FullRowSelect = true, LabelEdit = true, GridLines = true };
        list.Columns.Add("Name", 200);
        list.Columns.Add("Size", 100);
        var g1 = new ListViewGroup("Group A"); var g2 = new ListViewGroup("Group B");
        list.Groups.AddRange(new[] { g1, g2 });
        for (int i = 0; i < 8; i++)
            list.Items.Add(new ListViewItem(new[] { "Item " + (char)('H' - i), (i * 37 % 100).ToString() }, i % 2) { Group = i % 2 == 0 ? g1 : g2 });
        var sorter = new ColumnSorter();
        list.ListViewItemSorter = sorter;
        list.ColumnClick += (_, e) =>
        {
            sorter.Ascending = sorter.Column != e.Column || !sorter.Ascending;
            sorter.Column = e.Column;
            list.Sort();
            lv.Log($"sorted by column {e.Column} asc={sorter.Ascending}");
        };
        list.AfterLabelEdit += (_, e) => lv.Log($"label edit: '{e.Label}'");
        lv.AddControl(list);
        foreach (var v in new[] { View.LargeIcon, View.SmallIcon, View.List, View.Details, View.Tile })
        {
            var view = v;
            lv.AddButton(view.ToString(), () => list.View = view);
        }

        // ---- TreeView ----
        var tv = Add(pg, "treeview", "TreeView: expand, check boxes, rename",
            "Expand/collapse, tick boxes, select a node and press F2 to rename.");
        var tree = new TreeView { Width = 720, Height = 130, CheckBoxes = true, LabelEdit = true };
        var root = tree.Nodes.Add("Root");
        for (int i = 1; i <= 3; i++) { var n = root.Nodes.Add("Child " + i); n.Nodes.Add("Leaf " + i); }
        root.Expand();
        tree.AfterCheck += (_, e) => tv.Log($"checked '{e.Node!.Text}' = {e.Node.Checked}");
        tree.AfterLabelEdit += (_, e) => tv.Log($"renamed to '{e.Label}'");
        tv.AddControl(tree);
        tv.AddButton("Expand all", () => tree.ExpandAll());
        tv.AddButton("Collapse all", () => tree.CollapseAll());

        // ---- custom drawing ----
        var draw = Add(pg, "paint", "Custom painting + owner-draw",
            "The blue panel is a custom control with its own OnPaint and a moving circle. The list below is owner-drawn (alternating colours). Both should look right and not flicker.");
        draw.AddControl(new GradientPanel { Width = 720, Height = 70 });
        var owner = new ListBox { Width = 720, Height = 100, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 24 };
        for (int i = 1; i <= 8; i++) owner.Items.Add("Owner-drawn item " + i);
        owner.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            e.DrawBackground();
            using var bg = new SolidBrush(e.Index % 2 == 0 ? Color.FromArgb(235, 245, 255) : Color.FromArgb(255, 245, 235));
            if ((e.State & DrawItemState.Selected) == 0) e.Graphics.FillRectangle(bg, e.Bounds);
            using var fg = new SolidBrush(e.ForeColor);
            e.Graphics.DrawString((string)owner.Items[e.Index], e.Font!, fg, e.Bounds.X + 4, e.Bounds.Y + 3);
            e.DrawFocusRectangle();
        };
        draw.AddControl(owner);

        // ---- RichTextBox ----
        var rt = Add(pg, "richtext", "RichTextBox: formatting, save/load RTF",
            "Select some text and press Bold / Red. 'Save + reload' round-trips through an .rtf file; formatting must survive.");
        var rtb = new RichTextBox { Width = 720, Height = 90, Text = "Select part of this text and format it. Zażółć gęślą jaźń." };
        rt.AddControl(rtb);
        rt.AddButton("Bold", () => rtb.SelectionFont = new Font(rtb.SelectionFont ?? rtb.Font, (rtb.SelectionFont ?? rtb.Font).Style ^ FontStyle.Bold));
        rt.AddButton("Red", () => rtb.SelectionColor = Color.Red);
        rt.AddButton("Save + reload", () =>
        {
            string f = Path.Combine(Path.GetTempPath(), "n2w-test.rtf");
            rtb.SaveFile(f, RichTextBoxStreamType.RichText);
            rtb.Clear();
            rtb.LoadFile(f);
            rt.Log($"reloaded {new FileInfo(f).Length} bytes, text length {rtb.TextLength}");
        });
        rt.AddButton("Undo", () => rtb.Undo());

        // ---- assorted input controls ----
        var misc = Add(pg, "inputs", "Assorted controls + background work",
            "Move the slider, change the number and date, tick items; the log shows each event. 'Background worker' and 'Task.Run' must animate the bar without freezing the window.");
        var num = new NumericUpDown { Width = 80, Maximum = 1000 };
        num.ValueChanged += (_, _) => misc.Log("number " + num.Value);
        var track = new TrackBar { Width = 300, Maximum = 100, TickFrequency = 10 };
        track.Scroll += (_, _) => misc.Log("slider " + track.Value);
        var date = new DateTimePicker { Width = 180 };
        date.ValueChanged += (_, _) => misc.Log("date " + date.Value.ToShortDateString());
        var checks = new CheckedListBox { Width = 200, Height = 70 };
        checks.Items.AddRange(new object[] { "One", "Two", "Three" });
        checks.ItemCheck += (_, e) => misc.Log($"checked item {e.Index} -> {e.NewValue}");
        var bar = new ProgressBar { Width = 720, Maximum = 100 };
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Width = 720 };
        row.Controls.AddRange(new Control[] { num, date, track });
        misc.AddControl(row);
        misc.AddControl(checks);
        misc.AddControl(bar);
        misc.AddButton("Background worker 3s", () =>
        {
            var bw = new BackgroundWorker { WorkerReportsProgress = true };
            bw.DoWork += (s, _) => { for (int i = 1; i <= 30; i++) { Thread.Sleep(100); ((BackgroundWorker)s!).ReportProgress(i * 100 / 30); } };
            bw.ProgressChanged += (_, e) => bar.Value = e.ProgressPercentage;
            bw.RunWorkerCompleted += (_, _) => misc.Log("worker done");
            bw.RunWorkerAsync();
        });
        misc.AddButtonAsync("Task.Run 3s", async () =>
        {
            var progress = new Progress<int>(v => bar.Value = v);
            await Task.Run(() => { for (int i = 1; i <= 30; i++) { Thread.Sleep(100); ((IProgress<int>)progress).Report(i * 100 / 30); } });
            misc.Log("task done");
        });
    }
}
