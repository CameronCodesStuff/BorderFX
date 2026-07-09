using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace BorderFX;

internal static class AppIcons
{
    static Icon? cached;

    public static Icon Get()
    {
        if (cached != null) return cached;
        try
        {
            using var s = typeof(AppIcons).Assembly.GetManifestResourceStream("app.ico");
            if (s != null)
            {
                cached = new Icon(s);
                return cached;
            }
        }
        catch { }
        cached = Fallback();
        return cached;
    }

    static Icon Fallback()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
            Color.FromArgb(0, 229, 255), Color.FromArgb(255, 45, 149), 45f);
        using var pen = new Pen(brush, 4);
        g.DrawRectangle(pen, 5, 7, 22, 18);
        return Icon.FromHandle(bmp.GetHicon());
    }
}
