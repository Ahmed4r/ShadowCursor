# ShadowCursor

A voice buddy that follows your cursor, sees your screens, answers out loud and points.

Hold **Left Ctrl + Left Alt**, ask, release. Set your Groq key from the tray icon.

```powershell
dotnet run --project ShadowCursor.csproj
```

Releasing the keys sends your voice recording and screenshots of up to three monitors to the API.

## Click mode (experimental)
Say `Click the Search button` or `اضغط على زر البحث`. Ordinary questions remain pointer-only.
Review the confirmation dialog. A fresh screenshot must match the original exactly before the click is sent; animated screens may therefore cancel clicks. Escape cancels pending requests outside the confirmation dialog. Only one left click is supported; no autonomous multi-step execution or post-click verification yet.

Requires Windows and .NET 10 SDK. Run `dotnet test ShadowCursor.Tests/ShadowCursor.Tests.csproj` and `dotnet run --project ShadowCursor.csproj`.
