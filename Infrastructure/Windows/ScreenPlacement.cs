namespace ShadowCursor.Infrastructure.Windows;

public static class ScreenPlacement
{
    /// <summary>
    /// Keeps a popup inside a monitor's work area. All values are physical pixels.
    /// Monitors left of or above the primary one have negative coordinates.
    /// </summary>
    public static (double Left, double Top) Fit(
        double left, double top, double width, double height,
        double areaLeft, double areaTop, double areaRight, double areaBottom)
    {
        // No room to the right: flip to the other side of the cursor.
        if (left + width > areaRight) left -= width + 32;

        left = Math.Max(areaLeft, Math.Min(left, areaRight - width));
        top = Math.Max(areaTop, Math.Min(top, areaBottom - height));
        return (left, top);
    }
}
