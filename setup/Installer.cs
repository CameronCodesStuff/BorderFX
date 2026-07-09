using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace BorderFXSetup;

internal static class Installer
{
    public const string AppName = "BorderFX";
    public const string Version = "1.0.0";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BorderFX";

    public static string DefaultDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);

    static string StartMenuLnk =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk");

    static string DesktopLnk =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");

    public static void KillApp()
    {
        foreach (var p in Process.GetProcessesByName(AppName))
        {
            try { p.Kill(); p.WaitForExit(3000); } catch { }
        }
    }

    public static void Install(string dir, bool startMenu, bool desktop, bool startup, Action<string> log)
    {
        log("Stopping running instances...");
        KillApp();

        log("Creating " + dir);
        Directory.CreateDirectory(dir);

        string exePath = Path.Combine(dir, AppName + ".exe");
        log("Extracting " + AppName + ".exe");
        using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("BorderFX.exe")
               ?? throw new InvalidOperationException("Payload missing from installer."))
        using (var f = File.Create(exePath))
            res.CopyTo(f);

        log("Writing uninstaller");
        string uninstPath = Path.Combine(dir, "uninstall.exe");
        string self = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate setup executable.");
        if (!string.Equals(self, uninstPath, StringComparison.OrdinalIgnoreCase))
            File.Copy(self, uninstPath, true);

        if (startMenu)
        {
            log("Creating Start Menu shortcut");
            CreateShortcut(StartMenuLnk, exePath, dir);
        }

        if (desktop)
        {
            log("Creating desktop shortcut");
            CreateShortcut(DesktopLnk, exePath, dir);
        }

        using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (startup) key.SetValue(AppName, $"\"{exePath}\"");
            else key.DeleteValue(AppName, false);
        }

        log("Registering uninstall entry");
        using (var key = Registry.CurrentUser.CreateSubKey(UninstKey))
        {
            key.SetValue("DisplayName", AppName);
            key.SetValue("DisplayVersion", Version);
            key.SetValue("Publisher", "CameronCodesStuff");
            key.SetValue("InstallLocation", dir);
            key.SetValue("DisplayIcon", exePath);
            key.SetValue("UninstallString", $"\"{uninstPath}\" --uninstall");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            key.SetValue("EstimatedSize", (int)(new FileInfo(exePath).Length / 1024), RegistryValueKind.DWord);
        }

        log("Install complete");
    }

    public static void Uninstall(Action<string> log)
    {
        log("Stopping " + AppName);
        KillApp();

        log("Removing shortcuts");
        TryDelete(StartMenuLnk);
        TryDelete(DesktopLnk);

        log("Cleaning registry");
        try { using var k = Registry.CurrentUser.CreateSubKey(RunKey); k.DeleteValue(AppName, false); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false); } catch { }

        log("Removing settings");
        try
        {
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
            if (Directory.Exists(data)) Directory.Delete(data, true);
        }
        catch { }

        string dir = Path.GetDirectoryName(Environment.ProcessPath!)!;
        log("Removing " + dir);
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"{dir}\"",
            WindowStyle = ProcessWindowStyle.Hidden,
            CreateNoWindow = true,
            UseShellExecute = false
        };
        Process.Start(psi);
        log("Uninstall complete");
    }

    static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    static void CreateShortcut(string lnkPath, string target, string workDir)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell unavailable.");
        dynamic shell = Activator.CreateInstance(t)!;
        try
        {
            dynamic lnk = shell.CreateShortcut(lnkPath);
            lnk.TargetPath = target;
            lnk.WorkingDirectory = workDir;
            lnk.IconLocation = target + ",0";
            lnk.Description = "Neon window border customizer";
            lnk.Save();
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
        }
    }
}
