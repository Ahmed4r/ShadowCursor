using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ShadowCursor.Infrastructure.Windows;

public static class WindowStyles
{
    public static void EnableNoActivate(Window window)
    {
        var helper = new WindowInteropHelper(window);
        var hWnd = helper.EnsureHandle();

        var exStyle = NativeMethods.GetWindowLongPtr(hWnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST;
        NativeMethods.SetWindowLongPtr(hWnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
    }

    /// <summary>Positions a window near a point (physical pixels) on that point's monitor.</summary>
    public static void PlaceAt(Window window, double x, double y, double width, double height)
    {
        new WindowInteropHelper(window).EnsureHandle(); // Needed for DPI before the first Show.
        var dpi = GetDpiScale(window);
        var area = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)x, (int)y)).WorkingArea;

        var (left, top) = ScreenPlacement.Fit(x, y, width * dpi.X, height * dpi.Y,
            area.Left, area.Top, area.Right, area.Bottom);

        window.Left = left / dpi.X;
        window.Top = top / dpi.Y;
    }

    public static System.Windows.Point GetDpiScale(Visual visual)
    {
        var source = PresentationSource.FromVisual(visual);
        if (source?.CompositionTarget != null)
        {
            return new System.Windows.Point(
                source.CompositionTarget.TransformToDevice.M11,
                source.CompositionTarget.TransformToDevice.M22
            );
        }

        // Fallback default 96 DPI (1.0 scale)
        return new System.Windows.Point(1.0, 1.0);
    }
}
