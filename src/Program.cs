using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace BorderFX;

static class Program
{
    const string MutexName = @"Local\BorderFX_SingleInstance";
    const string ShowEventName = @"Local\BorderFX_ShowSettings";

    [STAThread]
    static void Main()
    {
        bool created = false;
        Mutex? mutex = null;
        try { mutex = new Mutex(true, MutexName, out created); }
        catch (AbandonedMutexException) { created = true; }

        if (!created)
        {
            bool otherAlive = false;
            int myId = Environment.ProcessId;
            foreach (var p in Process.GetProcessesByName("BorderFX"))
            {
                if (p.Id != myId) { otherAlive = true; break; }
            }

            if (otherAlive)
            {
                try
                {
                    using var evt = EventWaitHandle.OpenExisting(ShowEventName);
                    evt.Set();
                }
                catch
                {
                    MessageBox.Show("BorderFX is already running. Check the system tray (it may be hidden under the ^ arrow).",
                        "BorderFX", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            try
            {
                if (mutex != null && mutex.WaitOne(2000)) created = true;
            }
            catch (AbandonedMutexException) { created = true; }
            if (!created) return;
        }

        ApplicationConfiguration.Initialize();
        try { Native.SetPreferredAppMode(2); } catch { }

        if (Environment.OSVersion.Version.Build < 22000)
        {
            MessageBox.Show(
                "BorderFX requires Windows 11 (build 22000 or later).\n\nWindows 10 does not support per-window border colors.",
                "BorderFX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var context = new TrayContext();

        var listener = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    showEvent.WaitOne();
                    context.RequestShowSettings();
                }
                catch { return; }
            }
        })
        { IsBackground = true };
        listener.Start();

        Application.Run(context);
        GC.KeepAlive(mutex);
    }
}
