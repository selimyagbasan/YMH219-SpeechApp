using System.Speech.Synthesis;

namespace SpeechApp;

// Metni sese dönüştürür
public sealed class TextToSpeechService : IDisposable
{
    private SpeechSynthesizer? _synthesizer;
    private Prompt? _currentPrompt;

    public bool IsSpeaking => _currentPrompt is not null;
    public bool IsPaused { get; private set; }

    public event Action<Exception?>? Finished;

    public void Speak(string text)
    {
        Stop();
        if (_synthesizer is null)
        {
            _synthesizer = new SpeechSynthesizer();
            _synthesizer.SpeakCompleted += OnSpeakCompleted;
        }
        _synthesizer.SetOutputToDefaultAudioDevice();
        _currentPrompt = _synthesizer.SpeakAsync(text);
    }

    public void TogglePause()
    {
        if (_synthesizer is null || !IsSpeaking) return;

        if (IsPaused) _synthesizer.Resume();
        else _synthesizer.Pause();
        IsPaused = !IsPaused;
    }

    public void Stop()
    {
        if (_synthesizer is null) return;

        _currentPrompt = null;
        _synthesizer.SpeakAsyncCancelAll();
        // Duraklatılmış motor, iptalin tamamlanması için devam ettirilir
        if (IsPaused) _synthesizer.Resume();
        IsPaused = false;
    }

    private void OnSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
    {
        // İptal edilen eski okumaların bildirimi yok sayılır
        if (e.Prompt != _currentPrompt) return;

        _currentPrompt = null;
        IsPaused = false;
        Finished?.Invoke(e.Error);
    }

    public void Dispose()
    {
        Stop();
        _synthesizer?.Dispose();
        _synthesizer = null;
    }
}
