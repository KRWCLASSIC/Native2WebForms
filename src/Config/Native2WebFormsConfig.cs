#nullable enable
using System;
using System.Diagnostics;
using System.IO;

namespace Native2WebForms;

/// <summary>Where WebView2 keeps its profile (cache, cookies, logins) when the app does not pass an explicit folder.</summary>
public enum UserDataLocation
{
    /// <summary>%LOCALAPPDATA%\&lt;exe name&gt;\WebView2. Exe folder stays clean; data stays on this PC. (default)</summary>
    LocalAppData,

    /// <summary>&lt;exe path&gt;.WebView2 next to the exe. Fully portable: move the exe and its folder together.</summary>
    BesideExe,

    /// <summary>A fresh folder under %TEMP%, removed when the app exits. Nothing survives between runs.</summary>
    Temp,
}

/// <summary>
/// Developer-facing configuration. Normally set at build time with the MSBuild property
/// <c>Native2WebFormsUserData</c> (LocalAppData | BesideExe | Temp), which generates a module initializer that
/// assigns <see cref="UserData"/> before Main runs. You can also assign it yourself, before the first WebView2 is created.
/// </summary>
public static class Native2WebFormsConfig
{
    public static UserDataLocation UserData { get; set; } = UserDataLocation.LocalAppData;

    private const string TempSuffix = ".WebView2tmp";
    private static string? _tempFolder;

    internal static string ResolveUserDataFolder()
    {
        string processPath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Native2WebForms: Environment.ProcessPath is unavailable, cannot resolve the WebView2 user data folder.");
        string exeName = Path.GetFileNameWithoutExtension(processPath);

        switch (UserData)
        {
            case UserDataLocation.LocalAppData:
            {
                string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(root))
                    throw new InvalidOperationException("Native2WebForms: %LOCALAPPDATA% is unavailable. Set Native2WebFormsUserData to BesideExe or Temp, or pass a userDataFolder.");
                return Path.Combine(root, exeName, "WebView2");
            }

            case UserDataLocation.BesideExe:
                return processPath + ".WebView2";

            case UserDataLocation.Temp:
                return _tempFolder ??= CreateTempFolder(exeName);

            default:
                throw new InvalidOperationException("Native2WebForms: unknown UserDataLocation " + UserData);
        }
    }

    private static string CreateTempFolder(string exeName)
    {
        string temp = Path.GetTempPath();
        SweepStaleTempFolders(temp, exeName);

        string folder = Path.Combine(temp, $"{exeName}.{Environment.ProcessId}{TempSuffix}");
        Directory.CreateDirectory(folder);

        // On exit the controllers are already closed, but the browser process is still shutting down and holds
        // files in the profile. Wait for it (bounded), then delete. Anything still locked is removed by the
        // next run's sweep (the owning process id is no longer alive).
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            int[] pids;
            lock (_browserPids) pids = _browserPids.ToArray();
            foreach (int pid in pids)
            {
                try { using var p = Process.GetProcessById(pid); p.WaitForExit(5000); }
                catch (ArgumentException) { /* already gone */ }
            }
            TryDelete(folder);
        };
        return folder;
    }

    private static readonly System.Collections.Generic.List<int> _browserPids = new();

    /// <summary>Called when a WebView2 browser process is attached; only matters in Temp mode.</summary>
    internal static void TrackBrowserProcess(uint pid)
    {
        if (UserData != UserDataLocation.Temp) return;
        lock (_browserPids) _browserPids.Add((int)pid);
    }

    private static void SweepStaleTempFolders(string temp, string exeName)
    {
        string prefix = exeName + ".";
        foreach (string dir in Directory.EnumerateDirectories(temp, prefix + "*" + TempSuffix))
        {
            string name = Path.GetFileName(dir);
            string pidText = name.Substring(prefix.Length, name.Length - prefix.Length - TempSuffix.Length);
            if (!int.TryParse(pidText, out int pid) || IsProcessAlive(pid)) continue;
            TryDelete(dir);
        }
    }

    private static bool IsProcessAlive(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return !p.HasExited; }
        catch (ArgumentException) { return false; }
    }

    private static void TryDelete(string folder)
    {
        try { Directory.Delete(folder, recursive: true); }
        catch (IOException) { /* still in use; the next run sweeps it */ }
        catch (UnauthorizedAccessException) { /* same */ }
    }
}
