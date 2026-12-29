using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Windows.Threading;
using NAudio.Wave;
using Serilog;
using ShadowCursor.Features.AI;
using ShadowCursor.Features.Screen;
using ShadowCursor.Infrastructure.Windows;

namespace ShadowCursor.Companion;

/// <summary>Hold Left Ctrl + Left Alt, talk, release.</summary>
public sealed class Controller : IDisposable
{
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    private readonly Api _api;
    private readonly Buddy _buddy;
    private readonly SpeechSynthesizer _voice = new();
    private readonly DispatcherTimer _keys = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private WaveInEvent? _mic;
    private WaveFileWriter? _writer;
    private MemoryStream? _audio;
    private CancellationTokenSource _cts = new();

    public Controller(Api api, Buddy buddy)
    {
        _api = api;
        _buddy = buddy;
        _keys.Tick += (_, _) => OnTick();
        _keys.Start();
    }

    private static bool Down(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    private void OnTick()
    {
        if (Down(0x1B)) { _cts.Cancel(); _voice.SpeakAsyncCancelAll(); _buddy.Rest(); }
        var held = Down(0xA2) && Down(0xA4); // Left Ctrl + Left Alt (AltGr uses Right Alt)
        if (held && _mic == null) Start();
        else if (!held && _mic != null) _ = FinishAsync();
    }

    private void Start()
    {
        _cts.Cancel();
        _cts = new CancellationTokenSource();
        _voice.SpeakAsyncCancelAll();
        _buddy.Rest();
        try
        {
            _audio = new MemoryStream();
            _mic = new WaveInEvent { WaveFormat = new WaveFormat(16000, 16, 1) };
            _writer = new WaveFileWriter(_audio, _mic.WaveFormat);
            var writer = _writer;
            _mic.DataAvailable += (_, e) => { if (writer.CanWrite) writer.Write(e.Buffer, 0, e.BytesRecorded); };
            _mic.StartRecording();
            _buddy.Say("Listening…");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Microphone failed");
            _buddy.Say("I can't open the microphone.");
            _mic?.Dispose();
            _mic = null;
        }
    }

    private async Task FinishAsync()
    {
        var token = _cts.Token;
        _mic!.StopRecording();
        _mic.Dispose();
        _mic = null;
        _writer!.Dispose(); // finalizes the WAV header
        var wav = _audio!.ToArray();

        if (wav.Length < 16000) { _buddy.Rest(); return; } // under half a second

        try
        {
            _buddy.Say("");
            
            _buddy.Say("Thinking…");

            var question = await _api.TranscribeAsync(wav, token);
            if (question.Length == 0) { _buddy.Rest(); return; }
            var clickMode = System.Text.RegularExpressions.Regex.IsMatch(question,
                @"^\s*(?:(?:please|can you|could you|would you|i want you to|i need you to|ممكن|لو سمحت)\s+)*(?:click|open|launch|press|tap|start|اضغط|افتح|دوس|شغل)(?:\s|$)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            Log.Information("Request: {Question}; click mode: {Mode}", question, clickMode);
            _buddy.Hide();
            string text;
            ShadowCursor.Core.Models.PointTarget? point = null;
            try
            {
                await Task.Delay(200, token);
                if (clickMode && TaskbarTarget.TryFind(question, out var tx, out var ty, out var label))
                {
                    text = ExecuteTaskbarClick(label, tx, ty, token);
                }
                else
                {
                    var screens = ScreenCaptureService.CaptureAll();
                    var reply = await _api.AskAsync(question, screens, token, clickMode);
                    Log.Information("Vision reply: {Reply}", reply);
                    (text, point) = PointParser.Parse(reply);
                    token.ThrowIfCancellationRequested();
                if (point != null && point.Screen >= 1 && point.Screen <= screens.Count)
                {
                    var (x, y) = screens[point.Screen - 1].ToScreen(point.X, point.Y);
                    Log.Information("Mapped target {Label}: {X},{Y}", point.Label, x, y);
                    if (clickMode) text = ConfirmClick(point.Label, (int)Math.Round(x), (int)Math.Round(y), token);
                    else _buddy.PointAt(x, y);
                }
                else if (clickMode) text = "No valid target coordinates. No click performed.";
                }
            }
            finally { _buddy.Show(); }
            _buddy.Say(text);
            await SpeakAsync(text, token);
            await Task.Delay(TimeSpan.FromSeconds(point == null ? 4 : 8), token);
            _buddy.Rest();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            Log.Error(ex, "Request failed");
            if (!token.IsCancellationRequested) _buddy.Say("Something went wrong. Check your key and connection.");
        }
    }

    private static string ExecuteTaskbarClick(string label, int x, int y, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!System.Windows.Forms.Screen.AllScreens.Any(s => s.Bounds.Contains(x, y))) return "Target outside screen.";
        MouseActionService.Click(x, y);
        Log.Information("Taskbar click sent for {Label} at {X},{Y}", label, x, y);
        return "Clicked " + label + ".";
    }

    private static string ConfirmClick(string label, int x, int y, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!System.Windows.Forms.Screen.AllScreens.Any(s => s.Bounds.Contains(x, y))) return "Target outside screen.";
        if (!MouseActionService.Preview(x, y)) return "Could not move mouse.";
        var result = System.Windows.MessageBox.Show($"Click {label} at ({x}, {y})? Check the target before confirming.",
            "ShadowCursor — confirm click", System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question, System.Windows.MessageBoxResult.No);
        if (result != System.Windows.MessageBoxResult.Yes) return "Click cancelled.";
        token.ThrowIfCancellationRequested();
        MouseActionService.Click(x, y);
        Log.Information("Click sent at {X},{Y}", x, y);
        return "Click sent.";
    }

    private static bool IsArabic(string text) => text.Any(c => c is >= '\u0600' and <= '\u06FF');

    private async Task SpeakAsync(string text, CancellationToken token)
    {
        var chunks = Api.Chunk(text).ToList();
        var spoken = 0;
        try
        {
            // Fetch the next chunk while the current one plays, to shorten the gaps.
            Task<byte[]>? next = null;
            for (; spoken < chunks.Count; spoken++)
            {
                var current = next ?? _api.SynthesizeAsync(chunks[spoken], IsArabic(text), token);
                var audio = await current;
                next = spoken + 1 < chunks.Count ? _api.SynthesizeAsync(chunks[spoken + 1], IsArabic(text), token) : null;
                await PlayAsync(audio, token);
            }
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            Log.Warning(ex, "Speech API failed; using the Windows voice");
            await SpeakWithWindowsAsync(string.Join(" ", chunks.Skip(spoken)), token);
        }
    }

    private static async Task PlayAsync(byte[] audio, CancellationToken token)
    {
        // WAV files start with "RIFF"; anything else (such as MP3) goes through Media Foundation.
        using WaveStream reader = audio.AsSpan().StartsWith("RIFF"u8)
            ? new WaveFileReader(new MemoryStream(audio))
            : new StreamMediaFoundationReader(new MemoryStream(audio));
        using var output = new WaveOutEvent();
        var done = new TaskCompletionSource();
        output.PlaybackStopped += (_, e) =>
        {
            if (e.Exception != null) done.TrySetException(e.Exception);
            else done.TrySetResult();
        };
        output.Init(reader);
        output.Play();
        await done.Task.WaitAsync(token); // disposing the output stops playback on cancel
    }

    private async Task SpeakWithWindowsAsync(string text, CancellationToken token)
    {
        var language = IsArabic(text) ? "ar" : "en";
        var voice = _voice.GetInstalledVoices().FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == language);
        if (voice == null) return; // the bubble still shows the answer

        _voice.SelectVoice(voice.VoiceInfo.Name);
        _voice.SpeakAsync(text);
        while (_voice.State == SynthesizerState.Speaking) await Task.Delay(100, token);
    }

    public void Dispose()
    {
        _keys.Stop();
        _cts.Cancel();
        _mic?.Dispose();
        _voice.Dispose();
    }
}
