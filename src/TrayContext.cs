using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BorderFX;

public class TrayContext : ApplicationContext
{
    readonly NotifyIcon tray;
    readonly BorderEngine engine;
    readonly AppSettings settings;
    readonly ToolStripMenuItem enableItem;
    readonly System.Windows.Forms.Timer showPoll = new() { Interval = 250 };
    volatile bool showRequested;
    SettingsForm? form;

    public TrayContext()
    {
        settings = AppSettings.Load();
        engine = new BorderEngine(settings);

        bool syncing = false;
        enableItem = new ToolStripMenuItem("Enabled") { CheckOnClick = true, Checked = settings.Enabled };
        enableItem.CheckedChanged += (_, _) =>
        {
            if (syncing) return;
            if (enableItem.Checked) engine.Start(); else engine.Stop();
            settings.Enabled = enableItem.Checked;
            settings.Save();
        };

        var menu = new ContextMenuStrip();
        menu.Opening += (_, _) =>
        {
            syncing = true;
            enableItem.Checked = engine.Running;
            syncing = false;
        };
        menu.Items.Add("Settings", null, (_, _) => ShowSettings());
        menu.Items.Add(enableItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        tray = new NotifyIcon
        {
            Icon = AppIcons.Get(),
            Text = "BorderFX",
            Visible = true,
            ContextMenuStrip = menu
        };
        tray.DoubleClick += (_, _) => ShowSettings();

        showPoll.Tick += (_, _) =>
        {
            if (!showRequested) return;
            showRequested = false;
            ShowSettings();
        };
        showPoll.Start();

        if (settings.Enabled) engine.Start();
        ShowSettings();
    }

    public void RequestShowSettings() => showRequested = true;

    void ShowSettings()
    {
        if (form == null || form.IsDisposed) form = new SettingsForm(engine);
        form.Show();
        form.WindowState = FormWindowState.Normal;
        form.Activate();
    }

    void ExitApp()
    {
        showPoll.Stop();
        showPoll.Dispose();
        engine.Dispose();
        tray.Visible = false;
        tray.Dispose();
        ExitThread();
    }
}
