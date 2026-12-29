using System.Windows.Automation;
using System.Text.RegularExpressions;

namespace ShadowCursor.Infrastructure.Windows;

public static class TaskbarTarget
{
    public static bool TryFind(string question, out int x, out int y, out string label)
    {
        x = y = 0; label = "";
        var match = Regex.Match(question, @"^\s*(?:(?:please|can you|could you|would you|i want you to|i need you to|ممكن|لو سمحت)\s+)*(?:open|launch|click|press|tap|start|افتح|شغل|اضغط على|دوس على)\s+(?:the\s+)?(?<name>[\p{L}\p{N} ._-]+?)(?:\s+(?:icon|app|button|on the taskbar|in the taskbar|from the taskbar))*[.!?]?\s*$", RegexOptions.IgnoreCase);
        if (!match.Success) return false;
        var name = match.Groups["name"].Value.Trim();
        if (name.Length < 2) return false;
        try
        {
            var bars = AutomationElement.RootElement.FindAll(TreeScope.Children, new OrCondition(
                new PropertyCondition(AutomationElement.ClassNameProperty, "Shell_TrayWnd"),
                new PropertyCondition(AutomationElement.ClassNameProperty, "Shell_SecondaryTrayWnd")));
            var candidates = new List<AutomationElement>();
            foreach (AutomationElement bar in bars)
            foreach (AutomationElement button in bar.FindAll(TreeScope.Descendants, new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button), new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem), new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem))))
            {
                var title = button.Current.Name ?? "";
                if (!button.Current.IsOffscreen && !button.Current.BoundingRectangle.IsEmpty &&
                    (title.Equals(name, StringComparison.OrdinalIgnoreCase) || title.StartsWith(name + " -", StringComparison.OrdinalIgnoreCase) || title.StartsWith(name + ",", StringComparison.OrdinalIgnoreCase))) candidates.Add(button);
            }
            candidates = candidates.GroupBy(e => e.Current.BoundingRectangle).Select(g => g.First()).ToList();
            if (candidates.Count != 1) return false;
            var rect = candidates[0].Current.BoundingRectangle;
            x = (int)Math.Round(rect.Left + rect.Width / 2); y = (int)Math.Round(rect.Top + rect.Height / 2);
            label = candidates[0].Current.Name;
            return true;
        }
        catch (Exception ex) { Serilog.Log.Warning(ex, "Taskbar lookup failed"); return false; }
    }
}
