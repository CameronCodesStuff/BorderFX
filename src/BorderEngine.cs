using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace BorderFX;

public class BorderEngine : IDisposable
{
    readonly System.Windows.Forms.Timer timer = new() { Interval = 33 };
    readonly HashSet<IntPtr> touched = new();
    readonly List<IntPtr> targets = new();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly OverlayRenderer renderer = new();
    OverlayWindow? overlay;
    Bitmap? canvas;
    int frame;

    public AppSettings Settings { get; }
    public bool Running { get; private set; }
    public event Action<Color>? ColorTick;

    public BorderEngine(AppSettings settings)
    {
        Settings = settings;
        timer.Tick += OnTick;
    }

    public static bool IsOverlayMode(BorderMode m) => m >= BorderMode.Ripple;

    public void Start()
    {
        if (Running) return;
        Running = true;
        Enumerate();
        timer.Start();
    }

    public void Stop()
    {
        if (!Running) return;
        Running = false;
        timer.Stop();
        HideOverlay();
        RestoreAll();
    }

    public void RestoreAll()
    {
        foreach (var h in touched)
        {
            uint def = Native.DWMWA_COLOR_DEFAULT;
            Native.DwmSetWindowAttribute(h, Native.DWMWA_BORDER_COLOR, ref def, sizeof(uint));
        }
        touched.Clear();
    }

    void OnTick(object? sender, EventArgs e)
    {
        if (++frame % 20 == 0) Enumerate();
        if (frame % 600 == 0) touched.RemoveWhere(h => !Native.IsWindow(h));

        double time = clock.Elapsed.TotalSeconds;
        double period = Math.Max(0.6, 15.5 - Settings.Speed * 0.148);
        double phase = time / period % 1.0;

        IntPtr fg = Settings.ActiveOverride ? Native.GetForegroundWindow() : IntPtr.Zero;
        Color activeColor = ColorUtil.Parse(Settings.ActiveColor);

        for (int i = 0; i < targets.Count; i++)
        {
            var h = targets[i];
            Color c = Settings.ActiveOverride && h == fg ? activeColor : Compute(phase, time, period, i, targets.Count);
            Apply(h, c);
        }

        UpdateOverlay(time, phase);
        ColorTick?.Invoke(Compute(phase, time, period, 0, Math.Max(targets.Count, 1)));
    }

    Color Compute(double phase, double time, double period, int index, int count)
    {
        Color a = ColorUtil.Parse(Settings.PrimaryColor);
        Color b = ColorUtil.Parse(Settings.SecondaryColor);
        double wave = (Math.Sin(phase * Math.PI * 2) + 1) / 2;

        switch (Settings.Mode)
        {
            case BorderMode.Static:
                return a;
            case BorderMode.Rainbow:
                return ColorUtil.FromHsv(phase * 360, 1, 1);
            case BorderMode.Wave:
                return ColorUtil.FromHsv(phase * 360 + index * 360.0 / Math.Max(count, 1), 1, 1);
            case BorderMode.Pulse:
                return ColorUtil.Lerp(a, Color.Black, wave * 0.88);
            case BorderMode.Breathe:
                return ColorUtil.Lerp(a, b, wave);
            case BorderMode.Strobe:
                return (int)(phase * 8) % 2 == 0 ? a : b;
            case BorderMode.Gradient:
                var list = Settings.GradientColors.Select(ColorUtil.Parse).ToList();
                if (list.Count == 0) return a;
                if (list.Count == 1) return list[0];
                double x = phase * list.Count;
                int i0 = (int)x % list.Count;
                int i1 = (i0 + 1) % list.Count;
                return ColorUtil.Lerp(list[i0], list[i1], x - Math.Floor(x));
            case BorderMode.Heartbeat:
                double beat = Math.Max(Bump(phase, 0.10, 0.045), 0.7 * Bump(phase, 0.32, 0.055));
                return ColorUtil.Lerp(ColorUtil.Lerp(a, Color.Black, 0.85), a, beat);
            case BorderMode.Fire:
                return ColorUtil.FromHsv(8 + Noise(time * 9.0) * 30, 1, 0.62 + Noise(time * 23.0 + 5) * 0.38);
            case BorderMode.Aurora:
                double hue = 140 + Math.Sin(time * 0.35) * 60 + Math.Sin(time * 0.13 + 2) * 40;
                return ColorUtil.FromHsv(hue, 0.95, 0.72 + 0.28 * Noise(time * 1.3));
            case BorderMode.NeonFlicker:
                double n = Hash((int)(time * 24));
                if (n > 0.94) return ColorUtil.Lerp(a, Color.Black, 0.92);
                if (n > 0.86) return ColorUtil.Lerp(a, Color.Black, 0.55);
                return a;
            case BorderMode.ColorJump:
                int k = (int)(time / Math.Max(0.15, period / 8));
                return ColorUtil.FromHsv(Hash(k) * 360, 1, 1);
            default:
                return a;
        }
    }

    void UpdateOverlay(double time, double phase)
    {
        if (!IsOverlayMode(Settings.Mode))
        {
            HideOverlay();
            return;
        }

        IntPtr fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || !Native.IsWindow(fg) || Native.IsIconic(fg) ||
            (overlay != null && overlay.IsHandleCreated && fg == overlay.Handle) || !IsTarget(fg))
        {
            HideOverlay();
            return;
        }

        if (Native.DwmGetWindowAttribute(fg, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out Native.RECT r,
                Marshal.SizeOf<Native.RECT>()) != 0)
        {
            HideOverlay();
            return;
        }

        const int margin = 46;
        int fw = r.Right - r.Left, fh = r.Bottom - r.Top;
        int w = fw + margin * 2, h = fh + margin * 2;
        if (fw < 40 || fh < 40 || w > 8192 || h > 8192)
        {
            HideOverlay();
            return;
        }

        if (!Settings.ShowOnFullscreen && IsFullscreen(r))
        {
            HideOverlay();
            return;
        }

        overlay ??= new OverlayWindow();
        if (canvas == null || canvas.Width != w || canvas.Height != h)
        {
            canvas?.Dispose();
            canvas = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        }

        using (var g = Graphics.FromImage(canvas))
        {
            g.Clear(Color.Transparent);
            renderer.Draw(g, new Rectangle(margin, margin, fw, fh), Settings, time, phase);
        }

        overlay.EnsureShown();
        overlay.Render(canvas, new Point(r.Left - margin, r.Top - margin));
    }

    void HideOverlay()
    {
        if (overlay != null && overlay.Visible) overlay.Hide();
    }

    void Apply(IntPtr h, Color c)
    {
        uint v = ColorUtil.ToColorRef(c);
        if (Native.DwmSetWindowAttribute(h, Native.DWMWA_BORDER_COLOR, ref v, sizeof(uint)) == 0)
            touched.Add(h);
    }

    void Enumerate()
    {
        targets.Clear();
        Native.EnumWindows((h, _) =>
        {
            if (IsTarget(h)) targets.Add(h);
            return true;
        }, IntPtr.Zero);
    }

    static bool IsFullscreen(Native.RECT r)
    {
        var rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        var screen = Screen.FromRectangle(rect);
        var b = screen.Bounds;
        var w = screen.WorkingArea;
        bool coversBounds = rect.Left <= b.Left + 2 && rect.Top <= b.Top + 2 &&
                            rect.Right >= b.Right - 2 && rect.Bottom >= b.Bottom - 2;
        bool coversWork = rect.Left <= w.Left + 2 && rect.Top <= w.Top + 2 &&
                          rect.Right >= w.Right - 2 && rect.Bottom >= w.Bottom - 2;
        return coversBounds || coversWork;
    }

    static bool IsTarget(IntPtr h)
    {
        if (!Native.IsWindowVisible(h)) return false;
        if (Native.GetWindowTextLength(h) == 0) return false;
        long ex = (long)Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE);
        if ((ex & Native.WS_EX_TOOLWINDOW) != 0) return false;
        Native.DwmGetWindowAttribute(h, Native.DWMWA_CLOAKED, out uint cloaked, sizeof(uint));
        if (cloaked != 0) return false;
        var sb = new StringBuilder(256);
        Native.GetClassName(h, sb, 256);
        string cls = sb.ToString();
        foreach (var s in SkipClasses)
            if (cls == s) return false;
        return true;
    }

    static readonly string[] SkipClasses =
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow",
        "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland"
    };

    static double Bump(double x, double c, double w) => Math.Exp(-Math.Pow(x - c, 2) / (2 * w * w));

    static double Noise(double x) => (Math.Sin(x) + Math.Sin(x * 2.7 + 1.3) + Math.Sin(x * 0.9 + 4.1)) / 6 + 0.5;

    static double Hash(int n)
    {
        double v = Math.Sin(n * 127.1 + 311.7) * 43758.5453;
        return v - Math.Floor(v);
    }

    public void Dispose()
    {
        Stop();
        timer.Dispose();
        canvas?.Dispose();
        overlay?.Dispose();
    }
}
