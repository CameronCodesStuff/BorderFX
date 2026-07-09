using System;
using System.Threading;
using System.Windows.Forms;

namespace BorderFX;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "BorderFX_SingleInstance", out bool created);
        if (!created)
        {
            MessageBox.Show("BorderFX is already running. Check your system tray.", "BorderFX",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();

        if (Environment.OSVersion.Version.Build < 22000)
        {
            MessageBox.Show(
                "BorderFX requires Windows 11 (build 22000 or later).\n\nWindows 10 does not support per-window border colors.",
                "BorderFX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        Application.Run(new TrayContext());
    }
}
