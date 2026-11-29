namespace SpeechApp;

// Konuşma tanıma dili ve o dile ait Vosk model klasörü
public record SpeechLanguage(string Name, string ModelFolder)
{
    public static readonly SpeechLanguage[] All =
    {
        new("Türkçe", "vosk-model-small-tr-0.3"),
        new("English", "vosk-model-small-en-us-0.15")
    };

    public override string ToString() => Name;
}
