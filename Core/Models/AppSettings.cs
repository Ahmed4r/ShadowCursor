namespace ShadowCursor.Core.Models;

public class AppSettings
{
    public AiOptions Ai { get; set; } = new();
}

public class AiOptions
{
    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";
    public string VisionModel { get; set; } = "qwen/qwen3.8-27b";
    public string SpeechModel { get; set; } = "whisper-large-v3-turbo";
    /// <summary>Base URL of a custom TTS API; empty uses Groq Orpheus.</summary>
    public string TtsUrl { get; set; } = "";
    public string EnglishVoice { get; set; } = "hannah";
    public string ArabicVoice { get; set; } = "fahad";
}
