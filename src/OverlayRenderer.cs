using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace BorderFX;

public class OverlayRenderer
{
    public void Draw(Graphics g, Rectangle frame, AppSettings s, double time, double phase)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color a = ColorUtil.Parse(s.PrimaryColor);
        Color b = ColorUtil.Parse(s.SecondaryColor);
        float th = Math.Max(2, s.Thickness);
        int glow = Math.Clamp(s.Glow, 10, 100);

        switch (s.Mode)
        {
            case BorderMode.Ripple: DrawRipple(g, frame, a, b, th, glow, phase); break;
            case BorderMode.Comet: DrawComet(g, frame, a, b, th, glow, phase, 1); break;
            case BorderMode.DualComet: DrawComet(g, frame, a, b, th, glow, phase, 2); break;
            case BorderMode.SpectrumRing: DrawSpectrumRing(g, frame, th, phase); break;
            case BorderMode.Sparkle: DrawSparkle(g, frame, a, b, th, glow, phase); break;
        }
    }

    void DrawRipple(Graphics g, Rectangle f, Color a, Color b, float th, int glow, double phase)
    {
        using (var basePath = Rounded(f, 10))
        using (var basePen = new Pen(a, th))
            g.DrawPath(basePen, basePath);

        const int rings = 3;
        for (int i = 0; i < rings; i++)
        {
            double e = (phase * 3 + (double)i / rings) % 1.0;
            int expand = (int)(e * 38);
            int alpha = Math.Clamp((int)((1 - e) * glow * 2.3), 0, 230);
            if (alpha < 6) continue;
            var r = Rectangle.Inflate(f, expand, expand);
            using var path = Rounded(r, 10 + expand);
            using var pen = new Pen(Color.FromArgb(alpha, ColorUtil.Lerp(a, b, e)), Math.Max(1.5f, th * (float)(1 - e * 0.6)));
            g.DrawPath(pen, path);
        }
    }

    void DrawComet(Graphics g, Rectangle f, Color a, Color b, float th, int glow, double phase, int heads)
    {
        using (var path = Rounded(f, 10))
        using (var basePen = new Pen(Color.FromArgb(45, a), th))
            g.DrawPath(basePen, path);

        const int tail = 42;
        for (int h = 0; h < heads; h++)
        {
            double headT = (phase * 2 + (double)h / heads) % 1.0;
            Color headColor = heads == 2 && h == 1 ? b : a;
            Color tailColor = heads == 2 && h == 1 ? a : b;

            for (int i = tail - 1; i >= 0; i--)
            {
                double t = (headT - i * 0.0055 + 1) % 1.0;
                var p = PointOn(f, t);
                double k = 1 - (double)i / tail;
                int alpha = Math.Clamp((int)(k * k * glow * 2.4), 0, 255);
                if (alpha < 4) continue;
                float rad = (float)(th * (0.5 + k * 1.15));
                using var brush = new SolidBrush(Color.FromArgb(alpha, ColorUtil.Lerp(tailColor, headColor, k)));
                g.FillEllipse(brush, p.X - rad, p.Y - rad, rad * 2, rad * 2);
            }

            var hp = PointOn(f, headT);
            float gr = th * 3.4f;
            using var glowBrush = new SolidBrush(Color.FromArgb(Math.Clamp(glow, 10, 90), headColor));
            g.FillEllipse(glowBrush, hp.X - gr, hp.Y - gr, gr * 2, gr * 2);
            using var core = new SolidBrush(Color.White);
            float cr = th * 0.55f;
            g.FillEllipse(core, hp.X - cr, hp.Y - cr, cr * 2, cr * 2);
        }
    }

    void DrawSpectrumRing(Graphics g, Rectangle f, float th, double phase)
    {
        const int segs = 96;
        var prev = PointOn(f, 0);
        for (int i = 1; i <= segs; i++)
        {
            double t = (double)i / segs;
            var p = PointOn(f, t);
            double hue = (t * 360 - phase * 720) % 360;
            using var pen = new Pen(ColorUtil.FromHsv(hue, 1, 1), th)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(pen, prev, p);
            prev = p;
        }
    }

    void DrawSparkle(Graphics g, Rectangle f, Color a, Color b, float th, int glow, double phase)
    {
        using (var path = Rounded(f, 10))
        using (var basePen = new Pen(Color.FromArgb(90, a), Math.Max(1.5f, th * 0.7f)))
            g.DrawPath(basePen, path);

        const int count = 16;
        for (int i = 0; i < count; i++)
        {
            double offset = Hash(i * 13 + 1);
            double cycle = phase * 4 + offset;
            double life = cycle % 1.0;
            int seed = i * 31 + (int)Math.Floor(cycle);
            double pos = Hash(seed);
            double intensity = Math.Sin(life * Math.PI);
            int alpha = Math.Clamp((int)(intensity * glow * 2.4), 0, 255);
            if (alpha < 6) continue;

            var p = PointOn(f, pos);
            Color c = ColorUtil.Lerp(a, b, Hash(seed + 7));
            float r = (float)(th * (0.8 + intensity * 1.6));

            using var halo = new SolidBrush(Color.FromArgb(alpha / 3, c));
            g.FillEllipse(halo, p.X - r * 2, p.Y - r * 2, r * 4, r * 4);
            using var dot = new SolidBrush(Color.FromArgb(alpha, Color.White));
            g.FillEllipse(dot, p.X - r * 0.45f, p.Y - r * 0.45f, r * 0.9f, r * 0.9f);

            using var pen = new Pen(Color.FromArgb(alpha, c), 1.4f);
            g.DrawLine(pen, p.X - r * 1.7f, p.Y, p.X + r * 1.7f, p.Y);
            g.DrawLine(pen, p.X, p.Y - r * 1.7f, p.X, p.Y + r * 1.7f);
        }
    }

    static PointF PointOn(Rectangle f, double t)
    {
        t = ((t % 1) + 1) % 1;
        double w = f.Width, h = f.Height;
        double perimeter = 2 * (w + h);
        double d = t * perimeter;
        if (d < w) return new PointF(f.Left + (float)d, f.Top);
        d -= w;
        if (d < h) return new PointF(f.Right, f.Top + (float)d);
        d -= h;
        if (d < w) return new PointF(f.Right - (float)d, f.Bottom);
        d -= w;
        return new PointF(f.Left, f.Bottom - (float)d);
    }

    static double Hash(int n)
    {
        double x = Math.Sin(n * 127.1 + 311.7) * 43758.5453;
        return x - Math.Floor(x);
    }

    static GraphicsPath Rounded(Rectangle r, int rad)
    {
        rad = Math.Max(1, Math.Min(rad, Math.Min(r.Width, r.Height) / 2));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
        p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
        p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
        p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
        p.CloseFigure();
        return p;
    }
}
