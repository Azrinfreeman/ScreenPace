using System.Drawing.Drawing2D;
using ScreenPace.UI.Controls;

namespace ScreenPace.UI;

internal static class TrayIconRenderer
{
    internal static Bitmap Render(string text, Color? dot, bool paused, int size)
    {
        var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Gfx.FillRound(g, new RectangleF(0, 0, size, size), size * 0.28f, Theme.Accent);
            // Largest bold size at which the whole number fits the badge.
            float px = size * 0.74f;
            Font font;
            while (true)
            {
                font = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel);
                if (px <= 6f || g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width <= size * 0.92f) break;
                font.Dispose();
                px -= 0.5f;
            }
            using var fontScope = font;
            using var fore = new SolidBrush(Theme.AccentText);
            using var fmt = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(text, font, fore, new RectangleF(0, 0, size, size), fmt);
            if (dot.HasValue)
            {
                float d = size * 0.36f;
                var r = new RectangleF(size - d, size - d, d, d);
                using var ring = new SolidBrush(Theme.Bg);
                using var fill = new SolidBrush(dot.Value);
                g.FillEllipse(ring, RectangleF.Inflate(r, size * 0.06f, size * 0.06f));
                g.FillEllipse(fill, r);
                if (paused)
                {
                    float inset = Math.Max(1.25f, size * 0.08f);
                    g.FillEllipse(ring, RectangleF.Inflate(r, -inset, -inset));
                }
            }
        }
        return bmp;
    }
}
