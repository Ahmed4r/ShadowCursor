using ShadowCursor.Core.Models;
using ShadowCursor.Features.AI;
using Xunit;

namespace ShadowCursor.Tests;

public class ShadowCursorCoreTests
{
    [Fact]
    public void PointParser_ReadsTargetAndScreen()
    {
        var (text, point) = PointParser.Parse("Click Save. [POINT:500,250:save:screen2]");
        Assert.Equal("Click Save.", text);
        Assert.Equal(new PointTarget(500, 250, "save", 2), point);
    }

    [Fact]
    public void Chunk_KeepsEveryPieceWithinLimit()
    {
        var text = string.Join(" ", Enumerable.Repeat("word.", 100));
        var chunks = ShadowCursor.Companion.Api.Chunk(text).ToList();

        Assert.All(chunks, c => Assert.InRange(c.Length, 1, 200));
        Assert.Equal(text, string.Join(" ", chunks));
    }

    [Fact]
    public void ScreenCapture_MapsCoordinates()
    {
        var shot = new ScreenCapture(Array.Empty<byte>(), -1920, 0, 1920, 1080);
        Assert.Equal((-960.5d, 269.75d), shot.ToScreen(500, 250));
    }
}
