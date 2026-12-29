using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ShadowCursor.Infrastructure.Windows;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;

namespace ShadowCursor.Companion;

/// <summary>Click-through triangle that follows the mouse, shows state and flies to targets.</summary>
public sealed class Buddy : Window
{
    private readonly Polygon _arrow = new() { Points = new PointCollection { new(0, 0), new(16, 6), new(6, 16) } };
    private readonly TextBlock _text = new() { Foreground = Brushes.White, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 280 };
    private readonly Border _bubble;
    private Point? _target;
    private Point _position;

    public Buddy()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        SizeToContent = SizeToContent.WidthAndHeight;

        var blue = new SolidColorBrush(Color.FromRgb(51, 128, 255));
        _arrow.Fill = blue;
        _bubble = new Border
        {
            Background = blue, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 6, 10, 6),
            Margin = new Thickness(12, 2, 0, 0), Child = _text, Visibility = Visibility.Collapsed
        };
        var panel = new StackPanel();
        _arrow.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
        panel.Children.Add(_arrow);
        panel.Children.Add(_bubble);
        Content = panel;

        SourceInitialized += (_, _) =>
        {
            WindowStyles.EnableNoActivate(this);
            var handle = new WindowInteropHelper(this).Handle;
            var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
            NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(style | 0x20)); // click-through
        };

        var timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) => Follow();
        timer.Start();
    }

    private void Follow()
    {
        var mouse = System.Windows.Forms.Cursor.Position;
        var goal = _target ?? new Point(mouse.X + 22, mouse.Y + 18);
        _position += (goal - _position) * 0.18; // eased flight
        var dpi = WindowStyles.GetDpiScale(this);
        Left = _position.X / dpi.X;
        Top = _position.Y / dpi.Y;
    }

    public void Say(string text)
    {
        _text.Text = text;
        _text.FlowDirection = text.Any(c => c is >= '\u0600' and <= '\u06FF') ? System.Windows.FlowDirection.RightToLeft : System.Windows.FlowDirection.LeftToRight;
        _bubble.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    public void PointAt(double x, double y)
    {
        _target = new Point(x, y);
        _arrow.RenderTransform = new ScaleTransform(2, 2); // the tip stays on the target
    }

    public void Rest()
    {
        _target = null;
        _arrow.RenderTransform = Transform.Identity;
        Say("");
    }
}
