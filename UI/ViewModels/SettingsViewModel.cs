using System.Windows.Input;
using ShadowCursor.Core.Interfaces;
using ShadowCursor.UI.Common;

namespace ShadowCursor.UI.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly IApiKeyStore _apiKeyStore;
    private readonly IApiKeyStore _ttsUrlStore;
    private readonly IApiKeyStore _ttsKeyStore;
    private string _apiKey = string.Empty;
    private string _ttsUrl = string.Empty;

    public string TtsUrl
    {
        get => _ttsUrl;
        set => SetProperty(ref _ttsUrl, value);
    }

    public string TtsKey { get; set; } = string.Empty;
    private string _statusMessage = string.Empty;

    public string ApiKey
    {
        get => _apiKey;
        set => SetProperty(ref _apiKey, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand SaveCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand OpenGroqConsoleCommand { get; }
    public ICommand CloseCommand { get; }
    public event Action? CloseRequested;

    public SettingsViewModel(IApiKeyStore apiKeyStore, IApiKeyStore ttsUrlStore, IApiKeyStore ttsKeyStore)
    {
        _ttsUrlStore = ttsUrlStore;
        _ttsKeyStore = ttsKeyStore;
        _apiKeyStore = apiKeyStore;
        SaveCommand = new RelayCommand(Save);
        ClearCommand = new RelayCommand(Clear);
        OpenGroqConsoleCommand = new RelayCommand(OpenGroqConsole);
        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke());
        Load();
    }

    public void Load()
    {
        ApiKey = _apiKeyStore.GetApiKey();
        TtsUrl = _ttsUrlStore.GetApiKey();
        TtsKey = _ttsKeyStore.GetApiKey();
        StatusMessage = string.IsNullOrWhiteSpace(ApiKey) ? "No API key configured yet." : "A local API key is configured.";
    }

    private void Save()
    {
        // Saving an empty value deletes it.
        _apiKeyStore.SaveApiKey(ApiKey);
        _ttsUrlStore.SaveApiKey(TtsUrl);
        _ttsKeyStore.SaveApiKey(TtsKey);
        StatusMessage = "Saved.";
    }

    private void Clear()
    {
        _apiKeyStore.DeleteApiKey();
        _ttsUrlStore.DeleteApiKey();
        _ttsKeyStore.DeleteApiKey();
        ApiKey = TtsUrl = TtsKey = string.Empty;
        StatusMessage = "Cleared.";
    }

    private void OpenGroqConsole()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "https://console.groq.com/keys",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Serilog.Log.Warning(ex, "Failed to launch browser for Groq console.");
        }
    }
}
