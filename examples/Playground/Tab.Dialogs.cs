using System.Drawing.Printing;

namespace Playground;

public sealed partial class MainForm
{
    private void BuildDialogs()
    {
        var pg = Page("Dialogs / printing");

        var open = Add(pg, "dlg.open", "OpenFileDialog", "Pick one or several files. The log shows what comes back.");
        open.AddButton("Open...", () =>
        {
            using var d = new OpenFileDialog { Multiselect = true, Title = "Pick files", Filter = "All files|*.*|Text|*.txt" };
            var r = d.ShowDialog(this);
            open.Log($"{r}: " + string.Join(" | ", d.FileNames));
        });

        var save = Add(pg, "dlg.save", "SaveFileDialog", "Choose a name. (Nothing is written.)");
        save.AddButton("Save...", () =>
        {
            using var d = new SaveFileDialog { Filter = "Text|*.txt|All|*.*", DefaultExt = "txt", FileName = "test.txt", OverwritePrompt = true };
            var r = d.ShowDialog(this);
            save.Log($"{r}: {d.FileName}");
        });

        var folder = Add(pg, "dlg.folder", "FolderBrowserDialog", "Pick a folder.");
        folder.AddButton("Browse...", () =>
        {
            using var d = new FolderBrowserDialog { Description = "Pick a folder", UseDescriptionForTitle = true };
            var r = d.ShowDialog(this);
            folder.Log($"{r}: {d.SelectedPath}");
        });

        var color = Add(pg, "dlg.color", "ColorDialog", "Pick a colour, including a custom one (Define Custom Colors).");
        color.AddButton("Pick colour...", () =>
        {
            using var d = new ColorDialog { FullOpen = true };
            var r = d.ShowDialog(this);
            color.Log($"{r}: {d.Color}");
        });

        var font = Add(pg, "dlg.font", "FontDialog", "Pick a font, style, size and colour.");
        font.AddButton("Pick font...", () =>
        {
            using var d = new FontDialog { ShowColor = true };
            var r = d.ShowDialog(this);
            font.Log($"{r}: {d.Font}  colour {d.Color}");
        });

        var msg = Add(pg, "dlg.messagebox", "MessageBox variants",
            "Check icons, button sets, default button, and that the answer matches what you clicked.");
        msg.AddButton("Info OK", () => msg.Log("" + MessageBox.Show(this, "Info text", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information)));
        msg.AddButton("Warning OK/Cancel", () => msg.Log("" + MessageBox.Show(this, "Warning text", "Warning", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning)));
        msg.AddButton("Error Retry/Cancel", () => msg.Log("" + MessageBox.Show(this, "Error text", "Error", MessageBoxButtons.RetryCancel, MessageBoxIcon.Error)));
        msg.AddButton("Question Yes/No/Cancel", () => msg.Log("" + MessageBox.Show(this, "Question text?", "Question", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)));

        var modal = Add(pg, "dlg.customform", "Custom modal form",
            "A form with a TextBox and OK/Cancel (AcceptButton/CancelButton): Enter should accept, Esc should cancel.");
        modal.AddButton("Show form...", () =>
        {
            using var f = new Form { Text = "Enter a name", Width = 340, Height = 150, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
            var box = new TextBox { Left = 12, Top = 12, Width = 300 };
            var ok = new Button { Text = "OK", Left = 150, Top = 50, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", Left = 236, Top = 50, DialogResult = DialogResult.Cancel };
            f.Controls.AddRange(new Control[] { box, ok, cancel });
            f.AcceptButton = ok;
            f.CancelButton = cancel;
            var r = f.ShowDialog(this);
            modal.Log($"{r}: '{box.Text}'");
        });

        // ---- printing ----
        var print = Add(pg, "print", "Printing",
            "Choose 'Microsoft Print to PDF' (no paper needed). The document has 2 pages: a title, a frame and a coloured square.");
        var page = 0;
        PrintDocument MakeDoc()
        {
            var pd = new PrintDocument { DocumentName = "Native2WebForms test" };
            pd.BeginPrint += (_, _) => page = 0;
            pd.PrintPage += (_, e) =>
            {
                var g = e.Graphics!;
                using var f = new Font("Segoe UI", 20);
                g.DrawString($"Native2WebForms print test - page {page + 1}", f, Brushes.Black, e.MarginBounds.Left, e.MarginBounds.Top);
                g.DrawRectangle(Pens.Black, e.MarginBounds);
                using var bmp = MakeBitmap(page == 0 ? Color.SeaGreen : Color.SteelBlue, 200);
                g.DrawImage(bmp, e.MarginBounds.Left + 20, e.MarginBounds.Top + 80);
                page++;
                e.HasMorePages = page < 2;
            };
            return pd;
        }
        print.AddButton("Print preview", () =>
        {
            using var dlg = new PrintPreviewDialog { Document = MakeDoc(), Width = 900, Height = 700 };
            dlg.ShowDialog(this);
            print.Log("preview closed");
        });
        print.AddButton("Print...", () =>
        {
            var pd = MakeDoc();
            using var dlg = new PrintDialog { Document = pd, UseEXDialog = false };
            if (dlg.ShowDialog(this) == DialogResult.OK) { pd.Print(); print.Log("sent to " + pd.PrinterSettings.PrinterName); }
            else print.Log("print cancelled");
        });
        print.AddButton("Page setup...", () =>
        {
            using var dlg = new PageSetupDialog { Document = MakeDoc() };
            print.Log("" + dlg.ShowDialog(this));
        });
        print.AddButton("List printers", () =>
        {
            foreach (string p in PrinterSettings.InstalledPrinters) print.Log("printer: " + p);
        });
    }
}
