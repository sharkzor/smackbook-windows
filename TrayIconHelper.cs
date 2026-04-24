using System.Drawing;
using System.Drawing.Drawing2D;

static class TrayIconHelper
{
    /// <summary>Generates a 32×32 tray icon: blue circle with ◀ ▶ arrows.</summary>
    public static Icon Create()
    {
        const int S = 32;
        using var bmp = new Bitmap(S, S, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode     = SmoothingMode.AntiAlias;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.Clear(Color.Transparent);

        // Blue circle background
        using var bg = new SolidBrush(Color.FromArgb(255, 25, 105, 210));
        g.FillEllipse(bg, 1, 1, S - 2, S - 2);

        // Subtle inner highlight ring
        using var ring = new Pen(Color.FromArgb(60, 255, 255, 255), 1.5f);
        g.DrawEllipse(ring, 3, 3, S - 6, S - 6);

        // White arrows ◀ ▶
        using var arrow = new SolidBrush(Color.White);
        g.FillPolygon(arrow, new PointF[] { new(3,  16), new(11, 9), new(11, 23) });  // ◀
        g.FillPolygon(arrow, new PointF[] { new(29, 16), new(21, 9), new(21, 23) });  // ▶

        // Thin vertical divider in the centre
        using var div = new Pen(Color.FromArgb(160, 255, 255, 255), 1.5f);
        g.DrawLine(div, 16, 10, 16, 22);

        var hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }
}
