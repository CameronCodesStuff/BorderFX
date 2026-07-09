using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BorderFXSetup;

public class SetupForm : Form
{
    static readonly Color Bg = Color.FromArgb(11, 11, 18);
    static readonly Color Panel2 = Color.FromArgb(20, 20, 32);
    static readonly Color Fg = Color.FromArgb(225, 228, 240);
    static readonly Color Dim = Color.FromArgb(120, 124, 145);
    static readonly Color Accent = Color.FromArgb(0, 229, 255);
    static readonly Color Green = Color.FromArgb(57, 255, 20);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref uint value, int size);

    readonly bool uninstallMode;
    TextBox pathBox = null!;
    CheckBox startMenuCheck = null!, desktopCheck = null!, startupCheck = null!, runCheck = null!;
    Button actionBtn = null!;
    Label status = null!;
    ProgressBar bar = null!;
    bool finished;

    public SetupForm(bool uninstall)
    {
        uninstallMode = uninstall;
        Text = uninstall ? "BorderFX Uninstall" : "BorderFX Setup";
        ClientSize = new Size(480, uninstall ? 260 : 400);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        ForeColor = Fg;
        Font = new Font("Segoe UI", 9.5f);
        try
        {
            using var st = GetType().Assembly.GetManifestResourceStream("app.ico");
            if (st != null) Icon = new Icon(st);
        }
        catch { }

        if (uninstall) BuildUninstall(); else BuildInstall();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        uint dark = 1;
        DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(uint));
    }

    void Header(string sub)
    {
        if (Icon != null)
        {
            Controls.Add(new PictureBox
            {
                Location = new Point(18, 10),
                Size = new Size(42, 42),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent,
                Image = Icon.ToBitmap()
            });
        }
        Controls.Add(new Label
        {
            Text = "BORDER FX",
            Font = new Font("Segoe UI", 17f, FontStyle.Bold),
            ForeColor = Accent,
            AutoSize = true,
            Location = new Point(66, 14)
        });
        Controls.Add(new Label { Text = sub, ForeColor = Dim, AutoSize = true, Location = new Point(68, 46) });
    }

    void BuildInstall()
    {
        Header("setup — neon window border customizer");

        Controls.Add(new Label { Text = "INSTALL LOCATION", ForeColor = Dim, Font = new Font("Segoe UI", 8f, FontStyle.Bold), AutoSize = true, Location = new Point(20, 84) });
        pathBox = new TextBox
        {
            Text = Installer.DefaultDir,
            BackColor = Panel2,
            ForeColor = Fg,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(20, 106),
            Size = new Size(360, 26)
        };
        Controls.Add(pathBox);

        var browse = FlatButton("...", new Point(388, 105), new Size(72, 27));
        browse.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog { SelectedPath = pathBox.Text };
            if (dlg.ShowDialog() == DialogResult.OK)
                pathBox.Text = Path.Combine(dlg.SelectedPath, Installer.AppName);
        };
        Controls.Add(browse);

        Controls.Add(new Label { Text = "OPTIONS", ForeColor = Dim, Font = new Font("Segoe UI", 8f, FontStyle.Bold), AutoSize = true, Location = new Point(20, 150) });
        startMenuCheck = Check("Start Menu shortcut", 172, true);
        desktopCheck = Check("Desktop shortcut", 198, false);
        startupCheck = Check("Launch BorderFX when Windows starts", 224, false);
        runCheck = Check("Run BorderFX after install", 250, true);

        status = new Label { Text = "Ready to install.", ForeColor = Dim, AutoSize = true, Location = new Point(20, 292) };
        Controls.Add(status);

        bar = new ProgressBar { Location = new Point(20, 314), Size = new Size(440, 8), Style = ProgressBarStyle.Continuous };
        Controls.Add(bar);

        actionBtn = FlatButton("INSTALL", new Point(20, 340), new Size(440, 42));
        actionBtn.ForeColor = Accent;
        actionBtn.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        actionBtn.Click += async (_, _) =>
        {
            if (finished) { Close(); return; }
            await RunInstall();
        };
        Controls.Add(actionBtn);
    }

    void BuildUninstall()
    {
        Header("uninstall");

        Controls.Add(new Label
        {
            Text = "This will remove BorderFX, its shortcuts, startup entry,\nand saved settings. Window borders return to Windows defaults.",
            ForeColor = Fg,
            AutoSize = true,
            Location = new Point(22, 84)
        });

        status = new Label { Text = "", ForeColor = Dim, AutoSize = true, Location = new Point(20, 150) };
        Controls.Add(status);

        bar = new ProgressBar { Location = new Point(20, 172), Size = new Size(440, 8), Style = ProgressBarStyle.Continuous };
        Controls.Add(bar);

        actionBtn = FlatButton("UNINSTALL", new Point(20, 198), new Size(440, 42));
        actionBtn.ForeColor = Color.FromArgb(255, 60, 60);
        actionBtn.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        actionBtn.Click += async (_, _) => await RunUninstall();
        Controls.Add(actionBtn);
    }

    CheckBox Check(string text, int y, bool on)
    {
        var c = new CheckBox { Text = text, Checked = on, ForeColor = Fg, AutoSize = true, Location = new Point(22, y) };
        Controls.Add(c);
        return c;
    }

    Button FlatButton(string text, Point loc, Size size)
    {
        var b = new Button
        {
            Text = text,
            Location = loc,
            Size = size,
            FlatStyle = FlatStyle.Flat,
            BackColor = Panel2,
            ForeColor = Fg,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(50, 52, 70);
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 30, 46);
        return b;
    }

    void Log(string msg)
    {
        if (InvokeRequired) { BeginInvoke(() => Log(msg)); return; }
        status.Text = msg;
        bar.Value = Math.Min(bar.Value + 12, 95);
    }

    async Task RunInstall()
    {
        string dir = pathBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(dir))
        {
            MessageBox.Show("Pick an install folder.", "BorderFX Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        actionBtn.Enabled = false;
        bar.Value = 0;
        bool startMenu = startMenuCheck.Checked, desktop = desktopCheck.Checked, startup = startupCheck.Checked, run = runCheck.Checked;

        try
        {
            await Task.Run(() => Installer.Install(dir, startMenu, desktop, startup, Log));
            bar.Value = 100;
            status.ForeColor = Green;
            status.Text = "Installed to " + dir;
            finished = true;
            actionBtn.Text = "DONE";
            actionBtn.ForeColor = Green;
            actionBtn.Enabled = true;
            if (run) Process.Start(new ProcessStartInfo(Path.Combine(dir, "BorderFX.exe")) { UseShellExecute = true, WorkingDirectory = dir });
        }
        catch (Exception ex)
        {
            status.ForeColor = Color.FromArgb(255, 60, 60);
            status.Text = "Failed: " + ex.Message;
            actionBtn.Enabled = true;
        }
    }

    async Task RunUninstall()
    {
        actionBtn.Enabled = false;
        bar.Value = 0;
        try
        {
            await Task.Run(() => Installer.Uninstall(Log));
            bar.Value = 100;
            status.ForeColor = Green;
            status.Text = "BorderFX removed. This window will close.";
            await Task.Delay(1500);
            Close();
        }
        catch (Exception ex)
        {
            status.ForeColor = Color.FromArgb(255, 60, 60);
            status.Text = "Failed: " + ex.Message;
            actionBtn.Enabled = true;
        }
    }
}
