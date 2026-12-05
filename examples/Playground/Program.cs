using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Playground;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(args));
    }
}

public sealed partial class MainForm : Form
{
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly List<Card> _cards = new();
    private readonly Label _summary = new() { AutoSize = true, Margin = new Padding(12, 8, 0, 0) };

    public MainForm(string[] args)
    {
        Text = "Native2WebForms Playground";
        Width = 860;
        Height = 780;
        StartPosition = FormStartPosition.CenterScreen;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(6, 4, 6, 4) };
        var copy = new Button { Text = "Copy report", AutoSize = true };
        var save = new Button { Text = "Save report...", AutoSize = true };
        copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(BuildReport()); MessageBox.Show(this, "Report copied. Paste it to Claude.", "Playground"); }
            catch (Exception ex) { MessageBox.Show(this, ex.ToString(), "Copy failed"); }
        };
        save.Click += (_, _) =>
        {
            using var d = new SaveFileDialog { FileName = "playground-report.txt", Filter = "Text|*.txt" };
            if (d.ShowDialog(this) == DialogResult.OK) File.WriteAllText(d.FileName, BuildReport());
        };
        bar.Controls.AddRange(new Control[] { copy, save, _summary });

        Controls.Add(_tabs);
        Controls.Add(bar);

        BuildInput();
        BuildDialogs();
        BuildControls();
        BuildWindows();
        BuildWeb();
        BuildSystem();
        UpdateSummary();

        int tabArg = Array.IndexOf(args, "--tab");
        if (tabArg >= 0 && tabArg + 1 < args.Length && int.TryParse(args[tabArg + 1], out int tab) && tab >= 0 && tab < _tabs.TabPages.Count)
            _tabs.SelectedIndex = tab;

        // start every page scrolled to the top
        Shown += (_, _) =>
        {
            foreach (TabPage t in _tabs.TabPages)
                if (t.Controls.Count > 0 && t.Controls[0] is FlowLayoutPanel f) f.AutoScrollPosition = Point.Empty;
        };
    }

    // ---- infrastructure ----

    private FlowLayoutPanel Page(string title)
    {
        var tab = new TabPage(title);
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(8),
        };
        tab.Controls.Add(flow);
        _tabs.TabPages.Add(tab);
        return flow;
    }

    private Card Add(FlowLayoutPanel page, string id, string title, string help)
    {
        var card = new Card(id, title, help);
        card.Changed += UpdateSummary;
        page.Controls.Add(card);
        _cards.Add(card);
        return card;
    }

    private void UpdateSummary()
    {
        int works = _cards.Count(c => c.Status == "works");
        int broken = _cards.Count(c => c.Status == "broken");
        _summary.Text = $"works {works}   broken {broken}   untested {_cards.Count - works - broken}";
    }

    private string BuildReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Native2WebForms Playground report  " + DateTime.Now);
        sb.AppendLine("OS: " + Environment.OSVersion + "  arch: " + RuntimeInformation.ProcessArchitecture);
        sb.AppendLine("Runtime: " + RuntimeInformation.FrameworkDescription);
        sb.AppendLine("Exe: " + Environment.ProcessPath);
        sb.AppendLine("DPI: " + DeviceDpi + "  UserData: " + Native2WebForms.Native2WebFormsConfig.UserData);
        sb.AppendLine(_summary.Text);
        sb.AppendLine();
        foreach (var c in _cards)
        {
            string tag = c.Status == "works" ? "WORKS " : c.Status == "broken" ? "BROKEN" : "------";
            sb.AppendLine($"[{tag}] {c.Id}  -  {c.Title}");
            foreach (var line in c.LogText.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries))
                sb.AppendLine("          " + line);
        }
        return sb.ToString();
    }

    internal static Bitmap MakeBitmap(Color c, int size = 48)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.Clear(c);
        g.DrawRectangle(Pens.White, 3, 3, size - 7, size - 7);
        return bmp;
    }
}
