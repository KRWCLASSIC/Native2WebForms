using System.Configuration;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;

namespace Playground;

public sealed class PlaygroundSettings : ApplicationSettingsBase
{
    [UserScopedSetting, DefaultSettingValue("0")]
    public int Counter
    {
        get => (int)this[nameof(Counter)];
        set => this[nameof(Counter)] = value;
    }
}

public sealed partial class MainForm
{
    private readonly PlaygroundSettings _settings = new();

    private void BuildSystem()
    {
        var pg = Page("System");

        // ---- portable / single file ----
        var port = Add(pg, "portable", "Single-file check (nothing next to the exe)",
            "Press the button. It lists every file and folder beside the exe and every DLL loaded from outside Windows. For a clean single-file app the lists should be (almost) empty.");
        port.AddButton("Check", () =>
        {
            string dir = AppContext.BaseDirectory;
            port.Log("exe folder: " + dir);
            var entries = Directory.GetFileSystemEntries(dir).Select(Path.GetFileName).ToArray();
            port.Log($"entries beside exe ({entries.Length}): " + string.Join(", ", entries));
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var foreign = Process.GetCurrentProcess().Modules.Cast<ProcessModule>()
                .Where(m => !m.FileName.StartsWith(win, StringComparison.OrdinalIgnoreCase))
                .Select(m => m.ModuleName).ToArray();
            port.Log($"DLLs loaded from outside Windows ({foreign.Length}): " + string.Join(", ", foreign));
        });

        // ---- settings ----
        var set = Add(pg, "settings", "User settings that survive restarts",
            "Press Increment & Save a few times, close the Playground, start it again: the log should say the counter was loaded with that value.");
        set.Log("loaded at start: Counter = " + _settings.Counter);
        set.AddButton("Increment & Save", () => { _settings.Counter++; _settings.Save(); set.Log("saved Counter = " + _settings.Counter); });
        set.AddButton("Reset", () => { _settings.Reset(); set.Log("reset, Counter = " + _settings.Counter); });
        set.AddButton("Show settings file path", () => set.Log(ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath));

        // ---- accessibility ----
        var a11y = Add(pg, "a11y", "Accessibility (Narrator)",
            "Start Narrator (Win+Ctrl+Enter), click or Tab through the controls below: it should speak each one's name and role. 'Dump' prints what the app exposes.");
        var name = new TextBox { Width = 300, AccessibleName = "Name box", AccessibleDescription = "Type your name" };
        var go = new Button { Text = "Save", AccessibleName = "Save button", AccessibleDescription = "Saves the name" };
        var chk = new CheckBox { Text = "Subscribe", AccessibleName = "Subscribe checkbox" };
        a11y.AddControl(name); a11y.AddControl(go); a11y.AddControl(chk);
        a11y.AddButton("Dump", () =>
        {
            foreach (Control ctl in new Control[] { name, go, chk })
            {
                var ao = ctl.AccessibilityObject!;
                a11y.Log($"{ctl.GetType().Name}: name='{ao.Name}' role={ao.Role} state={ao.State} desc='{ao.Description}'");
            }
        });

        // ---- things that cannot work under NativeAOT (documenting the exact error) ----
        var limits = Add(pg, "limits", "Known-limit probes (these are EXPECTED to fail)",
            "Each button tries something NativeAOT can't do. 'Broken' here is normal; what matters is that you get a clear error and no crash. Mark 'Works' only if it unexpectedly works.");
        limits.AddButton("IE WebBrowser control", () =>
        {
            var f = new Form { Width = 500, Height = 300, Text = "WebBrowser (IE ActiveX)" };
            var wb = new WebBrowser { Dock = DockStyle.Fill };
            f.Controls.Add(wb);
            f.Show(this);
            wb.Navigate("about:blank");
            limits.Log("WebBrowser created");
        });
        limits.AddButton("COM by ProgID", () =>
        {
            var t = Type.GetTypeFromProgID("Scripting.FileSystemObject") ?? throw new Exception("ProgID not found");
            var o = Activator.CreateInstance(t)!;
            limits.Log("special folder: " + t.InvokeMember("GetSpecialFolder", BindingFlags.InvokeMethod, null, o, new object[] { 2 }));
        });
        limits.AddButton("dynamic", () =>
        {
            dynamic d = new System.Dynamic.ExpandoObject();
            d.x = 5;
            limits.Log("dynamic x = " + d.x);
        });
        limits.AddButton("Expression.Compile", () => limits.Log("compiled = " + Expression.Lambda<Func<int>>(Expression.Constant(42)).Compile()()));
        limits.AddButton("Reflection.Emit", () =>
        {
            var ab = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("dyn"), AssemblyBuilderAccess.Run);
            limits.Log("created " + ab.GetName().Name);
        });

        // ---- shell ----
        var shell = Add(pg, "shell", "Launching other programs",
            "Each button starts something outside the app.");
        shell.AddButton("Notepad", () => Process.Start("notepad.exe"));
        shell.AddButton("Open URL (default browser)", () => Process.Start(new ProcessStartInfo("https://example.com") { UseShellExecute = true }));
        shell.AddButton("Explorer: temp folder", () => Process.Start("explorer.exe", Path.GetTempPath()));

        // ---- crash handling ----
        var crash = Add(pg, "crash", "Unhandled exception behaviour",
            "'Throw on UI thread' should show the standard WinForms error dialog with Details; Continue should keep the app running. (This button is NOT wrapped in a try/catch on purpose.)");
        var throwBtn = new Button { Text = "Throw on UI thread", AutoSize = true };
        throwBtn.Click += (_, _) => throw new InvalidOperationException("test exception thrown by the playground");
        crash.AddControl(throwBtn);

        var env = Add(pg, "env", "Environment info", "Where things live and what the runtime reports.");
        env.AddButton("Show", () =>
        {
            env.Log("process: " + Environment.ProcessPath);
            env.Log("runtime: " + RuntimeInformation.FrameworkDescription + "  " + RuntimeInformation.ProcessArchitecture);
            env.Log("culture: " + System.Globalization.CultureInfo.CurrentCulture + " / UI " + System.Globalization.CultureInfo.CurrentUICulture);
            env.Log("working set MB: " + Environment.WorkingSet / 1024 / 1024);
            env.Log("WebView2 data mode: " + Native2WebForms.Native2WebFormsConfig.UserData);
        });
    }
}
