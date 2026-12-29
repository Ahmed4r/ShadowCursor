using System.Text.RegularExpressions;
using ShadowCursor.Core.Models;

namespace ShadowCursor.Features.AI;

public static partial class PointParser
{
    [GeneratedRegex(@"\[POINT:\s*(?:(?<x>\d{1,4})\s*,\s*(?<y>\d{1,4})(?:\s*:(?<label>[^\]:]*))?(?::\s*screen\s*(?<s>\d))?|none)\s*\]", RegexOptions.IgnoreCase)]
    private static partial Regex PointTag();

    [GeneratedRegex(@"<think>.*?</think>", RegexOptions.Singleline)]
    private static partial Regex Thinking();

    /// <summary>Removes reasoning and point tags from a reply and returns the last target.</summary>
    public static (string Text, PointTarget? Point) Parse(string reply)
    {
        var text = Thinking().Replace(reply, string.Empty);
        PointTarget? point = null;

        foreach (Match match in PointTag().Matches(text))
        {
            point = null;
            if (match.Groups["x"].Success)
            {
                point = new PointTarget(
                    int.Parse(match.Groups["x"].Value),
                    int.Parse(match.Groups["y"].Value),
                    match.Groups["label"].Value.Trim(),
                    match.Groups["s"].Success ? int.Parse(match.Groups["s"].Value) : 1);
            }
        }

        if (point is { } p && (p.X > 1000 || p.Y > 1000 || p.Screen < 1)) point = null;
        return (PointTag().Replace(text, string.Empty).Trim(), point);
    }
}
