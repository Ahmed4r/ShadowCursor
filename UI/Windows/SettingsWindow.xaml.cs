using System.ComponentModel;
using System.Windows;
using ShadowCursor.UI.ViewModels;

namespace ShadowCursor.UI.Windows;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        _viewModel.CloseRequested += Hide;
        Loaded += (_, _) => RefreshFields();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                RefreshFields();
            }
        };
    }

    private void RefreshFields()
    {
        _viewModel.Load();
        ApiKeyInput.Password = _viewModel.ApiKey;
        TtsKeyInput.Password = _viewModel.TtsKey;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }

    private void OnTtsKeyChanged(object sender, RoutedEventArgs e) => _viewModel.TtsKey = TtsKeyInput.Password;

    private void OnApiKeyChanged(object sender, RoutedEventArgs e) => _viewModel.ApiKey = ApiKeyInput.Password;
}
