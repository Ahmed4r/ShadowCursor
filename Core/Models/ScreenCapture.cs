namespace ShadowCursor.Core.Models;

/// <summary>A screenshot of one monitor. Position and size are physical screen pixels.</summary>
public record ScreenCapture(byte[] Jpeg, int Left, int Top, int Width, int Height)
{
    /// <summary>Maps the model's 0-1000 coordinates back to the screen.</summary>
    public (double X, double Y) ToScreen(int x, int y) =>
        (Left + Math.Clamp(x, 0, 1000) / 1000.0 * (Width - 1), Top + Math.Clamp(y, 0, 1000) / 1000.0 * (Height - 1));
}

public record PointTarget(int X, int Y, string Label, int Screen = 1);
