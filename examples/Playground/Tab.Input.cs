using System.Collections.Specialized;
using System.Text;

namespace Playground;

public sealed partial class MainForm
{
    private void BuildInput()
    {
        var pg = Page("Input / clipboard");

        // ---- drag & drop IN ----
        var dndIn = Add(pg, "dnd.in", "Drag & drop IN (from other apps)",
            "Drag a FILE from Explorer, TEXT from a browser/Notepad, or an IMAGE onto the box. The log lists what arrived.");
        var drop = new Label
        {
            Text = "Drop here", AllowDrop = true, Width = 720, Height = 70,
            BorderStyle = BorderStyle.FixedSingle, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.White,
        };
        drop.DragEnter += (_, e) => e.Effect = DragDropEffects.Copy;
        drop.DragDrop += (_, e) =>
        {
            try
            {
                var d = e.Data!;
                dndIn.Log("formats: " + string.Join(", ", d.GetFormats()));
                if (d.GetDataPresent(DataFormats.FileDrop)) dndIn.Log("files: " + string.Join(" | ", (string[])d.GetData(DataFormats.FileDrop)!));
                if (d.GetDataPresent(DataFormats.UnicodeText)) dndIn.Log("text: " + d.GetData(DataFormats.UnicodeText));
                if (d.GetDataPresent(DataFormats.Bitmap)) dndIn.Log("bitmap: " + (d.GetData(DataFormats.Bitmap) as Bitmap)?.Size);
            }
            catch (Exception ex) { dndIn.Fail(ex); }
        };
        dndIn.AddControl(drop);

        // ---- drag & drop OUT ----
        var dndOut = Add(pg, "dnd.out", "Drag & drop OUT (to other apps)",
            "Press the mouse on the yellow box and drag it into Notepad (text) or an Explorer folder (a file).");
        var src = new Label
        {
            Text = "Drag me", Width = 720, Height = 50, BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.LightYellow,
        };
        src.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            try
            {
                string file = Path.Combine(Path.GetTempPath(), "n2w-drag.txt");
                File.WriteAllText(file, "dragged from Native2WebForms playground");
                var data = new DataObject();
                data.SetText("text from the playground");
                data.SetFileDropList(new StringCollection { file });
                var r = src.DoDragDrop(data, DragDropEffects.Copy | DragDropEffects.Move);
                dndOut.Log("DoDragDrop result: " + r);
            }
            catch (Exception ex) { dndOut.Fail(ex); }
        };
        dndOut.AddControl(src);

        // ---- clipboard ----
        var clip = Add(pg, "clipboard", "Clipboard with other apps",
            "Use the buttons to put things on the clipboard, paste them into another app, then copy something in another app (text, an image from Paint, files in Explorer) and press Read.");
        clip.AddButton("Copy text", () => { Clipboard.SetText("Zażółć gęślą jaźń 日本語 😀"); clip.Log("text copied"); });
        clip.AddButton("Copy image", () => { Clipboard.SetImage(MakeBitmap(Color.OrangeRed, 96)); clip.Log("image copied"); });
        clip.AddButton("Copy file", () =>
        {
            string f = Path.Combine(Path.GetTempPath(), "n2w-clip.txt");
            File.WriteAllText(f, "clipboard file");
            Clipboard.SetFileDropList(new StringCollection { f });
            clip.Log("file copied: " + f);
        });
        clip.AddButton("Read clipboard", () =>
        {
            var d = Clipboard.GetDataObject();
            clip.Log("formats: " + (d == null ? "(none)" : string.Join(", ", d.GetFormats())));
            if (Clipboard.ContainsText()) clip.Log("text: " + Clipboard.GetText());
            if (Clipboard.ContainsImage()) { using var img = Clipboard.GetImage(); clip.Log("image: " + img?.Size); }
            if (Clipboard.ContainsFileDropList()) clip.Log("files: " + string.Join(" | ", Clipboard.GetFileDropList().Cast<string>()));
        });

        // ---- keyboard / IME ----
        var kb = Add(pg, "keyboard", "Keyboard, Unicode, IME",
            "Type here: Polish letters (ąęśżźćńół), emoji, and if you have one an IME (Japanese/Chinese). Try Ctrl+Z, Ctrl+A, arrow keys, Shift-select.");
        var tb = new TextBox { Multiline = true, Width = 720, Height = 60, AcceptsReturn = true };
        tb.KeyDown += (_, e) => kb.Log($"KeyDown {e.KeyCode} ctrl={e.Control} shift={e.Shift} alt={e.Alt}");
        kb.AddControl(tb);
        kb.AddButton("Show text as code points", () =>
        {
            var sb = new StringBuilder();
            foreach (var r in tb.Text.EnumerateRunes()) sb.Append("U+" + r.Value.ToString("X4") + " ");
            kb.Log(sb.ToString());
        });

        // ---- mouse ----
        var mouse = Add(pg, "mouse", "Mouse, wheel, double-click",
            "Click, right-click, double-click and scroll the wheel over the grey box. Hold Shift/Ctrl while scrolling.");
        var area = new Panel { Width = 720, Height = 60, BackColor = Color.Gainsboro };
        string Mods() => Control.ModifierKeys == Keys.None ? "no modifiers" : Control.ModifierKeys.ToString();
        area.MouseDown += (_, e) => mouse.Log($"MouseDown {e.Button} at {e.Location} clicks={e.Clicks}  [{Mods()}]");
        area.MouseWheel += (_, e) => mouse.Log($"Wheel delta={e.Delta}  [{Mods()}]");
        area.DoubleClick += (_, _) => mouse.Log($"DoubleClick  [{Mods()}]");
        area.MouseEnter += (_, _) => area.Focus();
        mouse.AddControl(area);

        // ---- menus / shortcuts ----
        var menus = Add(pg, "menus", "Menus, shortcut keys, toolbar, context menu",
            "Use the menu, press Ctrl+Shift+T / Ctrl+Shift+O anywhere in the window, click the toolbar button, right-click the blue box.");
        var ms = new MenuStrip { Dock = DockStyle.None, Width = 720 };
        var file = new ToolStripMenuItem("File");
        var t1 = new ToolStripMenuItem("Test one") { ShortcutKeys = Keys.Control | Keys.Shift | Keys.T };
        var t2 = new ToolStripMenuItem("Test two") { ShortcutKeys = Keys.Control | Keys.Shift | Keys.O };
        t1.Click += (_, _) => menus.Log("menu: Test one");
        t2.Click += (_, _) => menus.Log("menu: Test two");
        file.DropDownItems.AddRange(new ToolStripItem[] { t1, t2, new ToolStripSeparator(), new ToolStripMenuItem("Disabled") { Enabled = false } });
        ms.Items.Add(file);
        var ts = new ToolStrip { Dock = DockStyle.None, Width = 720 };
        var tbtn = new ToolStripButton("Toolbar button");
        tbtn.Click += (_, _) => menus.Log("toolbar button");
        ts.Items.Add(tbtn);
        var ctxBox = new Label { Text = "Right-click me", Width = 720, Height = 40, BackColor = Color.LightSteelBlue, TextAlign = ContentAlignment.MiddleCenter };
        var ctx = new ContextMenuStrip();
        ctx.Items.Add("Context item A", null, (_, _) => menus.Log("context: A"));
        ctx.Items.Add("Context item B", null, (_, _) => menus.Log("context: B"));
        ctxBox.ContextMenuStrip = ctx;
        menus.AddControl(ms);
        menus.AddControl(ts);
        menus.AddControl(ctxBox);
    }
}
