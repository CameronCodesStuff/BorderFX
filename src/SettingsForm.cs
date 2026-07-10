using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BorderFX;

public class SettingsForm : Form
{
    static readonly Color Bg = Color.FromArgb(11, 11, 18);
    static readonly Color Panel2 = Color.FromArgb(20, 20, 32);
    static readonly Color Panel3 = Color.FromArgb(30, 30, 46);
    static readonly Color Fg = Color.FromArgb(225, 228, 240);
    static readonly Color Dim = Color.FromArgb(120, 124, 145);
    static readonly Color Accent = Color.FromArgb(0, 229, 255);
    static readonly Color[] Presets =
    {
        Color.FromArgb(0, 229, 255), Color.FromArgb(255, 45, 149), Color.FromArgb(124, 77, 255),
        Color.FromArgb(57, 255, 20), Color.FromArgb(255, 107, 53), Color.FromArgb(255, 221, 0),
        Color.FromArgb(255, 23, 68), Color.FromArgb(255, 255, 255)
    };
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    static readonly (BorderMode Mode, string Name, string Desc)[] Modes =
    {
        (BorderMode.Static, "Static", "One solid color on every window."),
        (BorderMode.Rainbow, "Rainbow", "Every window cycles through the full spectrum together."),
        (BorderMode.Wave, "Wave", "Rainbow with a different hue per window, sweeping in sync."),
        (BorderMode.Pulse, "Pulse", "Primary color breathes down to black and back."),
        (BorderMode.Breathe, "Breathe", "Smooth fade between primary and secondary."),
        (BorderMode.Strobe, "Strobe", "Hard flashing between primary and secondary."),
        (BorderMode.Gradient, "Gradient", "Cycles through your custom color list below."),
        (BorderMode.Heartbeat, "Heartbeat", "Double-thump pulse of the primary color."),
        (BorderMode.Fire, "Fire", "Flickering ember tones, like a campfire."),
        (BorderMode.Aurora, "Aurora", "Slow drifting northern-lights hues."),
        (BorderMode.NeonFlicker, "Neon Flicker", "Faulty neon sign with random dropouts."),
        (BorderMode.ColorJump, "Color Jump", "Snaps to a random color on every beat."),
        (BorderMode.Ripple, "Ripple", "FOCUS FX \u2014 rings ripple outward around the focused window."),
        (BorderMode.Comet, "Comet", "FOCUS FX \u2014 a glowing comet orbits the focused window."),
        (BorderMode.DualComet, "Dual Comet", "FOCUS FX \u2014 two comets chase each other around the border."),
        (BorderMode.SpectrumRing, "Spectrum Ring", "FOCUS FX \u2014 a rainbow marches around the focused window."),
        (BorderMode.Sparkle, "Sparkle", "FOCUS FX \u2014 glints twinkle along the focused window's border.")
    };

    readonly BorderEngine engine;
    readonly AppSettings s;
    readonly List<Button> modeButtons = new();
    readonly ToolTip tips = new();

    Panel content = null!;
    Panel preview = null!;
    Label modeDesc = null!;
    TrackBar speedBar = null!, thickBar = null!, glowBar = null!;
    Panel primarySwatch = null!, secondarySwatch = null!, activeSwatch = null!;
    FlowLayoutPanel gradientFlow = null!;
    CheckBox activeCheck = null!, startupCheck = null!, fullscreenCheck = null!;
    Button toggleBtn = null!;
    Color previewColor = Color.Cyan;

    public SettingsForm(BorderEngine engine)
    {
        this.engine = engine;
        s = engine.Settings;

        Text = "BorderFX";
        ClientSize = new Size(474, 700);
        MinimumSize = new Size(492, 420);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        ForeColor = Fg;
        Font = new Font("Segoe UI", 9.5f);
        Icon = AppIcons.Get();

        content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Bg,
            AutoScroll = true,
            AutoScrollMinSize = new Size(452, 862)
        };
        Controls.Add(content);

        Build();
        engine.ColorTick += OnColorTick;
        FormClosed += (_, _) => engine.ColorTick -= OnColorTick;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        uint dark = 1;
        Native.DwmSetWindowAttribute(Handle, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(uint));
        try { Native.SetWindowTheme(content.Handle, "DarkMode_Explorer", null); } catch { }
    }

    void OnColorTick(Color c)
    {
        previewColor = c;
        if (preview.IsHandleCreated) preview.Invalidate();
    }

    void Build()
    {
        var logo = new PictureBox
        {
            Location = new Point(18, 10),
            Size = new Size(42, 42),
            SizeMode = PictureBoxSizeMode.StretchImage,
            BackColor = Color.Transparent,
            Image = AppIcons.Get().ToBitmap()
        };
        content.Controls.Add(logo);

        content.Controls.Add(new Label
        {
            Text = "BORDER FX",
            Font = new Font("Segoe UI", 17f, FontStyle.Bold),
            ForeColor = Accent,
            AutoSize = true,
            Location = new Point(66, 12)
        });
        content.Controls.Add(new Label
        {
            Text = "window border customizer",
            ForeColor = Dim,
            AutoSize = true,
            Location = new Point(68, 44)
        });

        toggleBtn = FlatButton("", new Point(332, 18), new Size(100, 34));
        toggleBtn.Click += (_, _) =>
        {
            if (engine.Running) engine.Stop(); else engine.Start();
            s.Enabled = engine.Running;
            s.Save();
            UpdateToggle();
        };
        content.Controls.Add(toggleBtn);
        UpdateToggle();

        preview = new Panel { Location = new Point(20, 62), Size = new Size(412, 78), BackColor = Bg };
        preview.Paint += PaintPreview;
        typeof(Panel).GetProperty("DoubleBuffered",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(preview, true);
        content.Controls.Add(preview);

        content.Controls.Add(Section("EFFECT", 148));
        int cols = 3, bw = 132, bh = 30, gap = 6;
        for (int i = 0; i < Modes.Length; i++)
        {
            var m = Modes[i];
            var btn = new Button
            {
                Text = m.Name,
                Tag = m.Mode,
                Location = new Point(20 + i % cols * (bw + gap), 168 + i / cols * (bh + gap)),
                Size = new Size(bw, bh),
                FlatStyle = FlatStyle.Flat,
                BackColor = Panel2,
                ForeColor = Fg,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.75f)
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(50, 52, 70);
            btn.FlatAppearance.MouseOverBackColor = Panel3;
            btn.Click += (_, _) =>
            {
                s.Mode = (BorderMode)btn.Tag!;
                s.Save();
                UpdateModeButtons();
            };
            tips.SetToolTip(btn, m.Desc);
            modeButtons.Add(btn);
            content.Controls.Add(btn);
        }

        int afterGrid = 168 + (Modes.Length + cols - 1) / cols * (bh + gap) + 6;
        modeDesc = new Label
        {
            Location = new Point(20, afterGrid),
            Size = new Size(412, 34),
            ForeColor = Dim,
            Font = new Font("Segoe UI", 8.75f)
        };
        content.Controls.Add(modeDesc);
        UpdateModeButtons();

        int sy = afterGrid + 40;
        speedBar = Slider("SPEED", 20, sy, 1, 100, s.Speed, v => { s.Speed = v; s.Save(); });
        thickBar = Slider("THICKNESS", 164, sy, 2, 12, Math.Clamp(s.Thickness, 2, 12), v => { s.Thickness = v; s.Save(); });
        glowBar = Slider("GLOW", 308, sy, 10, 100, Math.Clamp(s.Glow, 10, 100), v => { s.Glow = v; s.Save(); });

        var thickReset = new Button
        {
            Text = "RESET",
            Location = new Point(238, sy - 3),
            Size = new Size(50, 18),
            FlatStyle = FlatStyle.Flat,
            BackColor = Panel2,
            ForeColor = Dim,
            Font = new Font("Segoe UI", 7f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        thickReset.FlatAppearance.BorderColor = Color.FromArgb(50, 52, 70);
        thickReset.FlatAppearance.MouseOverBackColor = Panel3;
        tips.SetToolTip(thickReset, "Reset thickness to default (4)");
        thickReset.Click += (_, _) => thickBar.Value = 4;
        content.Controls.Add(thickReset);
        thickReset.BringToFront();

        int cy = sy + 66;
        content.Controls.Add(Section("COLORS", cy));
        primarySwatch = Swatch(new Point(20, cy + 22), ColorUtil.Parse(s.PrimaryColor), c => { s.PrimaryColor = ColorUtil.ToHex(c); s.Save(); });
        content.Controls.Add(primarySwatch);
        content.Controls.Add(SwatchLabel("Primary", 60, cy + 30));
        secondarySwatch = Swatch(new Point(152, cy + 22), ColorUtil.Parse(s.SecondaryColor), c => { s.SecondaryColor = ColorUtil.ToHex(c); s.Save(); });
        content.Controls.Add(secondarySwatch);
        content.Controls.Add(SwatchLabel("Secondary", 192, cy + 30));
        activeSwatch = Swatch(new Point(300, cy + 22), ColorUtil.Parse(s.ActiveColor), c => { s.ActiveColor = ColorUtil.ToHex(c); s.Save(); });
        content.Controls.Add(activeSwatch);
        content.Controls.Add(SwatchLabel("Active", 340, cy + 30));

        int py = cy + 66;
        content.Controls.Add(Section("PRESETS", py));
        for (int i = 0; i < Presets.Length; i++)
        {
            var p = Presets[i];
            var sw = new Panel { Location = new Point(20 + i * 44, py + 22), Size = new Size(32, 32), BackColor = p, Cursor = Cursors.Hand };
            tips.SetToolTip(sw, "Set as primary color");
            sw.Click += (_, _) =>
            {
                s.PrimaryColor = ColorUtil.ToHex(p);
                primarySwatch.BackColor = p;
                s.Save();
            };
            content.Controls.Add(sw);
        }

        int gy = py + 66;
        content.Controls.Add(Section("CUSTOM GRADIENT   (click: edit \u00b7 right-click: remove)", gy));
        gradientFlow = new FlowLayoutPanel
        {
            Location = new Point(20, gy + 22),
            Size = new Size(412, 38),
            BackColor = Bg,
            WrapContents = false
        };
        content.Controls.Add(gradientFlow);
        RebuildGradient();

        int ky = gy + 68;
        fullscreenCheck = new CheckBox
        {
            Text = "Show Focus FX on fullscreen && maximized windows",
            Checked = s.ShowOnFullscreen,
            ForeColor = Fg,
            AutoSize = true,
            Location = new Point(22, ky)
        };
        tips.SetToolTip(fullscreenCheck, "Untick to hide Ripple / Comet / Spectrum Ring / Sparkle when a window fills the screen");
        fullscreenCheck.CheckedChanged += (_, _) => { s.ShowOnFullscreen = fullscreenCheck.Checked; s.Save(); };
        content.Controls.Add(fullscreenCheck);

        activeCheck = new CheckBox
        {
            Text = "Focused window always uses the Active color",
            Checked = s.ActiveOverride,
            ForeColor = Fg,
            AutoSize = true,
            Location = new Point(22, ky + 26)
        };
        activeCheck.CheckedChanged += (_, _) => { s.ActiveOverride = activeCheck.Checked; s.Save(); };
        content.Controls.Add(activeCheck);

        startupCheck = new CheckBox
        {
            Text = "Launch BorderFX at startup",
            Checked = IsStartupEnabled(),
            ForeColor = Fg,
            AutoSize = true,
            Location = new Point(22, ky + 52)
        };
        startupCheck.CheckedChanged += (_, _) => SetStartup(startupCheck.Checked);
        content.Controls.Add(startupCheck);

        var resetBtn = FlatButton("Reset borders to Windows default", new Point(20, ky + 86), new Size(412, 38));
        resetBtn.Click += (_, _) =>
        {
            engine.Stop();
            s.Enabled = false;
            s.Save();
            UpdateToggle();
        };
        content.Controls.Add(resetBtn);
    }

    TrackBar Slider(string label, int x, int y, int min, int max, int val, Action<int> onChange)
    {
        content.Controls.Add(new Label
        {
            Text = label,
            ForeColor = Dim,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(x, y)
        });
        var bar = new TrackBar
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(val, min, max),
            TickStyle = TickStyle.None,
            BackColor = Bg,
            Location = new Point(x - 4, y + 18),
            Size = new Size(136, 32)
        };
        bar.ValueChanged += (_, _) => onChange(bar.Value);
        content.Controls.Add(bar);
        return bar;
    }

    void UpdateToggle()
    {
        toggleBtn.Text = engine.Running ? "ENABLED" : "DISABLED";
        toggleBtn.ForeColor = engine.Running ? Color.FromArgb(57, 255, 20) : Color.FromArgb(255, 60, 60);
    }

    void UpdateModeButtons()
    {
        foreach (var b in modeButtons)
        {
            bool sel = (BorderMode)b.Tag! == s.Mode;
            b.BackColor = sel ? Panel3 : Panel2;
            b.ForeColor = sel ? Accent : Fg;
            b.FlatAppearance.BorderColor = sel ? Accent : Color.FromArgb(50, 52, 70);
        }
        foreach (var m in Modes)
            if (m.Mode == s.Mode) { modeDesc.Text = m.Desc; break; }
    }

    void RebuildGradient()
    {
        gradientFlow.Controls.Clear();
        for (int i = 0; i < s.GradientColors.Count; i++)
        {
            int idx = i;
            var sw = new Panel
            {
                Size = new Size(32, 32),
                Margin = new Padding(0, 0, 10, 0),
                BackColor = ColorUtil.Parse(s.GradientColors[idx]),
                Cursor = Cursors.Hand
            };
            sw.MouseUp += (_, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    if (s.GradientColors.Count > 1)
                    {
                        s.GradientColors.RemoveAt(idx);
                        s.Save();
                        RebuildGradient();
                    }
                }
                else
                {
                    var c = PickColor(sw.BackColor);
                    if (c.HasValue)
                    {
                        s.GradientColors[idx] = ColorUtil.ToHex(c.Value);
                        s.Save();
                        RebuildGradient();
                    }
                }
            };
            gradientFlow.Controls.Add(sw);
        }

        var add = new Button
        {
            Text = "+",
            Size = new Size(32, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Panel2,
            ForeColor = Accent,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        add.FlatAppearance.BorderColor = Color.FromArgb(50, 52, 70);
        tips.SetToolTip(add, "Add a color to the gradient");
        add.Click += (_, _) =>
        {
            if (s.GradientColors.Count >= 10) return;
            var c = PickColor(Accent);
            if (c.HasValue)
            {
                s.GradientColors.Add(ColorUtil.ToHex(c.Value));
                s.Save();
                RebuildGradient();
            }
        };
        gradientFlow.Controls.Add(add);
    }

    Panel Swatch(Point loc, Color initial, Action<Color> onPick)
    {
        var p = new Panel { Location = loc, Size = new Size(32, 32), BackColor = initial, Cursor = Cursors.Hand };
        tips.SetToolTip(p, "Click to change");
        p.Click += (_, _) =>
        {
            var c = PickColor(p.BackColor);
            if (c.HasValue)
            {
                p.BackColor = c.Value;
                onPick(c.Value);
            }
        };
        return p;
    }

    static Color? PickColor(Color initial)
    {
        using var dlg = new ColorDialog { Color = initial, FullOpen = true };
        return dlg.ShowDialog() == DialogResult.OK ? dlg.Color : null;
    }

    Label Section(string text, int y) => new()
    {
        Text = text,
        ForeColor = Dim,
        Font = new Font("Segoe UI", 8f, FontStyle.Bold),
        AutoSize = true,
        Location = new Point(20, y)
    };

    Label SwatchLabel(string text, int x, int y) => new()
    {
        Text = text,
        ForeColor = Fg,
        AutoSize = true,
        Location = new Point(x, y)
    };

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
        b.FlatAppearance.MouseOverBackColor = Panel3;
        return b;
    }

    void PaintPreview(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(76, 6, 260, 64);

        using var glow1 = new Pen(Color.FromArgb(40, previewColor), 9);
        using var glow2 = new Pen(Color.FromArgb(90, previewColor), 5);
        using var line = new Pen(previewColor, 2.4f);
        using var body = new SolidBrush(Color.FromArgb(26, 26, 40));
        using var bar = new SolidBrush(Color.FromArgb(36, 36, 54));

        using var path = Rounded(rect, 8);
        g.FillPath(body, path);
        g.FillRectangle(bar, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, 16));
        g.DrawPath(glow1, path);
        g.DrawPath(glow2, path);
        g.DrawPath(line, path);

        using var dot = new SolidBrush(Dim);
        g.FillEllipse(dot, rect.Right - 18, rect.Y + 6, 7, 7);
        g.FillEllipse(dot, rect.Right - 31, rect.Y + 6, 7, 7);
    }

    static GraphicsPath Rounded(Rectangle r, int rad)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
        p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
        p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
        p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
        p.CloseFigure();
        return p;
    }

    static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("BorderFX") != null;
    }

    static void SetStartup(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) key.SetValue("BorderFX", $"\"{Application.ExecutablePath}\"");
        else key.DeleteValue("BorderFX", false);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnFormClosing(e);
    }
}
