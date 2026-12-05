namespace Playground;

/// <summary>One manual test: a title, instructions, action buttons, a log box and Works / Broken marks.</summary>
public sealed class Card : Panel
{
    public string Id { get; }
    public string Title { get; }
    public string Status { get; private set; } = "untested";
    public event Action? Changed;

    private readonly FlowLayoutPanel _actions;
    private readonly FlowLayoutPanel _extra;
    private readonly TextBox _log;
    private readonly Label _statusLabel;

    public Card(string id, string title, string help)
    {
        Id = id;
        Title = title;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Width = 760;
        Margin = new Padding(4, 4, 4, 12);
        Padding = new Padding(8);
        BorderStyle = BorderStyle.FixedSingle;

        var inner = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Location = Point.Empty,
        };

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            UseMnemonic = false,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 2),
        };
        var helpLabel = new Label
        {
            Text = help,
            AutoSize = true,
            UseMnemonic = false,
            MaximumSize = new Size(720, 0),
            Margin = new Padding(0, 0, 0, 6),
        };
        _actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MaximumSize = new Size(730, 0),
            Margin = new Padding(0, 0, 0, 4),
        };
        _extra = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, 4),
        };
        _log = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Width = 725,
            Height = 66,
            Font = new Font("Consolas", 9f),
            Margin = new Padding(0, 0, 0, 4),
        };

        var marks = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, WrapContents = false };
        var works = new Button { Text = "Works", AutoSize = true, BackColor = Color.FromArgb(200, 235, 200) };
        var broken = new Button { Text = "Broken", AutoSize = true, BackColor = Color.FromArgb(245, 200, 200) };
        _statusLabel = new Label { Text = "untested", AutoSize = true, Margin = new Padding(10, 7, 0, 0) };
        works.Click += (_, _) => Mark("works");
        broken.Click += (_, _) => Mark("broken");
        marks.Controls.AddRange(new Control[] { works, broken, _statusLabel });

        inner.Controls.AddRange(new Control[] { titleLabel, helpLabel, _actions, _extra, _log, marks });
        Controls.Add(inner);
    }

    public Button AddButton(string text, Action action)
    {
        var b = new Button { Text = text, AutoSize = true };
        b.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { Fail(ex); }
        };
        _actions.Controls.Add(b);
        return b;
    }

    public Button AddButtonAsync(string text, Func<Task> action)
    {
        var b = new Button { Text = text, AutoSize = true };
        b.Click += async (_, _) =>
        {
            try { await action(); }
            catch (Exception ex) { Fail(ex); }
        };
        _actions.Controls.Add(b);
        return b;
    }

    public void AddControl(Control c) => _extra.Controls.Add(c);

    public void Log(string text)
    {
        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}\r\n");
    }

    public void Fail(Exception ex)
    {
        Log("EXCEPTION " + ex.GetType().Name + ": " + ex.Message.Replace("\r", " ").Replace("\n", " "));
        if (ex.InnerException != null) Log("  inner: " + ex.InnerException.GetType().Name + ": " + ex.InnerException.Message.Replace("\r", " ").Replace("\n", " "));
        Mark("broken");
    }

    public string LogText => _log.Text;

    public void Mark(string status)
    {
        Status = status;
        _statusLabel.Text = status;
        BackColor = status switch
        {
            "works" => Color.FromArgb(232, 247, 232),
            "broken" => Color.FromArgb(250, 232, 232),
            _ => SystemColors.Control,
        };
        Changed?.Invoke();
    }
}
