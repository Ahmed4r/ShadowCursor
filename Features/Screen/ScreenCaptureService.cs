using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using ShadowCursor.Core.Models;

namespace ShadowCursor.Features.Screen;

public static class ScreenCaptureService
{
    private const int MaxWidth = 1600;

    /// <summary>Captures up to three monitors, the one under the cursor first.</summary>
    public static List<ScreenCapture> CaptureAll() =>
        System.Windows.Forms.Screen.AllScreens
            .OrderByDescending(s => s.Bounds.Contains(System.Windows.Forms.Cursor.Position))
            .Take(3)
            .Select(s => Capture(s.Bounds))
            .ToList();

    private static ScreenCapture Capture(Rectangle bounds)
    {

        using var full = new Bitmap(bounds.Width, bounds.Height);
        using (var g = Graphics.FromImage(full))
        {
            g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size);
        }

        var scale = Math.Min(1.0, (double)MaxWidth / bounds.Width);
        using var small = new Bitmap((int)(bounds.Width * scale), (int)(bounds.Height * scale));
        using (var g = Graphics.FromImage(small))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(full, 0, 0, small.Width, small.Height);
        }

        using var stream = new MemoryStream();
        small.Save(stream, ImageFormat.Jpeg);

        return new ScreenCapture(stream.ToArray(), bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }
}
