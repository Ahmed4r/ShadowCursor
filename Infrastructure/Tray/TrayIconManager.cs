using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Serilog;
using Application = System.Windows.Application;

namespace ShadowCursor.Infrastructure.Tray;

public sealed class TrayIconManager : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private bool _disposed;

    public event Action? ExitRequested;
    public event Action? SettingsRequested;

    public TrayIconManager()
    {
        _notifyIcon = new NotifyIcon
        {
            Text = "ShadowCursor - AI Assistant",
            Visible = true,
            Icon = CreateSparkleIcon()
        };

        var contextMenu = new ContextMenuStrip();

        var titleItem = new ToolStripMenuItem("ShadowCursor AI")
        {
            Enabled = false,
            Font = new System.Drawing.Font(System.Drawing.SystemFonts.DefaultFont, FontStyle.Bold)
        };
        contextMenu.Items.Add(titleItem);

        var statusItem = new ToolStripMenuItem("Hold Left Ctrl + Left Alt to talk")
        {
            Enabled = false
        };
        contextMenu.Items.Add(statusItem);

        contextMenu.Items.Add(new ToolStripSeparator());

        var settingsItem = new ToolStripMenuItem("Settings...", null, OnSettingsClicked);
        contextMenu.Items.Add(settingsItem);

        var exitItem = new ToolStripMenuItem("Exit ShadowCursor", null, OnExitClicked);
        contextMenu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = contextMenu;
        Log.Information("System tray icon initialized.");
    }

    private void OnSettingsClicked(object? sender, EventArgs e) => SettingsRequested?.Invoke();

    private void OnExitClicked(object? sender, EventArgs e)
    {
        Log.Information("Exit requested from system tray icon.");
        ExitRequested?.Invoke();
        Application.Current?.Shutdown();
    }

    private static Icon CreateSparkleIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Dark circular background
        using var bgBrush = new SolidBrush(Color.FromArgb(20, 22, 34));
        g.FillEllipse(bgBrush, 1, 1, 30, 30);

        // Monochrome border
        using var pen = new Pen(Color.FromArgb(235, 235, 235), 2);
        g.DrawEllipse(pen, 2, 2, 28, 28);

        // Draw 4-point sparkle star in center
        var points = new System.Drawing.PointF[]
        {
            new(16, 6),
            new(19, 13),
            new(26, 16),
            new(19, 19),
            new(16, 26),
            new(13, 19),
            new(6, 16),
            new(13, 13)
        };

        using var starBrush = new SolidBrush(Color.FromArgb(245, 245, 245));
        g.FillPolygon(starBrush, points);

        var iconHandle = bitmap.GetHicon();
        return Icon.FromHandle(iconHandle);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _disposed = true;
            Log.Information("System tray icon disposed.");
        }
    }
}
