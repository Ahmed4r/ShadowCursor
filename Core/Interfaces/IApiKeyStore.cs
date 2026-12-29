namespace ShadowCursor.Core.Interfaces;

/// <summary>Stores a user-supplied production API key outside the app installation.</summary>
public interface IApiKeyStore
{
    string GetApiKey();
    void SaveApiKey(string apiKey);
    void DeleteApiKey();
    bool HasApiKey();
}
