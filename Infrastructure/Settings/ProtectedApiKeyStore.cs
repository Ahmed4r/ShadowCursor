using System.Security.Cryptography;
using System.Text;
using System.IO;
using Serilog;
using ShadowCursor.Core.Interfaces;

namespace ShadowCursor.Infrastructure.Settings;

/// <summary>Encrypts the key with Windows DPAPI for the current Windows user, stored with the app installation.</summary>
public sealed class ProtectedApiKeyStore : IApiKeyStore
{
    private readonly string _appLocalFilePath;
    private readonly string _appDataFilePath;

    public ProtectedApiKeyStore(string fileName = "api-key.dat")
    {
        // 1. Primary: Save in the application directory so it is deleted when the app is removed
        _appLocalFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);

        // 2. Fallback: User LocalApplicationData in case install directory is read-only (e.g. Program Files)
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ShadowCursor");
        _appDataFilePath = Path.Combine(appDataDir, fileName);
    }

    public string GetApiKey()
    {
        try
        {
            // Try app installation directory first
            if (File.Exists(_appLocalFilePath))
            {
                var encrypted = File.ReadAllBytes(_appLocalFilePath);
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser)).Trim();
            }

            // Fallback to LocalAppData
            if (File.Exists(_appDataFilePath))
            {
                var encrypted = File.ReadAllBytes(_appDataFilePath);
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser)).Trim();
            }

            return string.Empty;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not read the locally stored API key.");
            return string.Empty;
        }
    }

    public void SaveApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            DeleteApiKey();
            return;
        }

        var encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(apiKey.Trim()), null, DataProtectionScope.CurrentUser);

        try
        {
            // Try saving alongside app install first
            File.WriteAllBytes(_appLocalFilePath, encrypted);
            Log.Information("Saved encrypted API key in application installation directory.");

            // Remove legacy AppData copy if it exists to keep storage clean
            if (File.Exists(_appDataFilePath))
            {
                File.Delete(_appDataFilePath);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not write API key to application directory. Falling back to LocalAppData.");
            try
            {
                var dir = Path.GetDirectoryName(_appDataFilePath)!;
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(_appDataFilePath, encrypted);
                Log.Information("Saved encrypted API key in LocalAppData fallback directory.");
            }
            catch (Exception fallbackEx)
            {
                Log.Error(fallbackEx, "Failed to write API key to LocalAppData fallback.");
            }
        }
    }

    public void DeleteApiKey()
    {
        try
        {
            if (File.Exists(_appLocalFilePath))
            {
                File.Delete(_appLocalFilePath);
            }
            if (File.Exists(_appDataFilePath))
            {
                File.Delete(_appDataFilePath);
            }
            Log.Information("Deleted stored API key.");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to delete stored API key.");
        }
    }

    public bool HasApiKey()
    {
        return !string.IsNullOrWhiteSpace(GetApiKey());
    }
}
