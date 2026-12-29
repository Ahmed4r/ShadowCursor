using System.IO;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Serilog;
using ShadowCursor.Companion;
using ShadowCursor.Core.Models;
using ShadowCursor.Infrastructure.Settings;
using ShadowCursor.Infrastructure.Tray;
using ShadowCursor.UI.ViewModels;
using ShadowCursor.UI.Windows;

namespace ShadowCursor;

public partial class App : System.Windows.Application
{
    private Mutex? _single;
    private TrayIconManager? _tray;
    private Controller? _controller;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, @"Local\ShadowCursor.SingleInstance", out var first);
        if (!first) { Shutdown(); return; }

        Log.Logger = new LoggerConfiguration().WriteTo.File(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShadowCursor", "logs", "app-.log"),
            rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7).CreateLogger();
        DispatcherUnhandledException += (_, args) => { Log.Error(args.Exception, "Unhandled"); args.Handled = true; };

        var settings = new AppSettings();
        new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true).Build().Bind(settings);

        var keys = new ProtectedApiKeyStore();
        var ttsUrl = new ProtectedApiKeyStore("tts-url.dat");
        var ttsKey = new ProtectedApiKeyStore("tts-key.dat");
        var settingsWindow = new SettingsWindow(new SettingsViewModel(keys, ttsUrl, ttsKey));
        _tray = new TrayIconManager();
        _tray.SettingsRequested += () => { settingsWindow.Show(); settingsWindow.Activate(); };

        var buddy = new Buddy();
        buddy.Show();
        _controller = new Controller(new Api(settings.Ai, keys.GetApiKey, ttsUrl.GetApiKey, ttsKey.GetApiKey), buddy);
        if (!keys.HasApiKey()) settingsWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _tray?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
