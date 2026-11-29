using System.Text.Json;
using NAudio.Wave;
using Vosk;

namespace SpeechApp;

// Mikrofon sesini (NAudio) Vosk ile bilgisayarda, internetsiz olarak metne dönüştürür
public sealed class SpeechToTextService : IDisposable
{
    private const int SampleRate = 16000;

    // Bir dinleme oturumuna ait nesneler
    private sealed class Session
    {
        public required WaveInEvent Microphone { get; init; }
        public required VoskRecognizer Recognizer { get; init; }
        public bool Closed { get; set; }
    }

    private readonly Dictionary<string, Model> _models = new(); // yüklenen modeller saklanır
    private SynchronizationContext? _uiContext;
    private Session? _session;

    public bool IsListening => _session is not null;
    public string LanguageName { get; private set; } = "";

    public event Action<string>? TextRecognized;
    public event Action<Exception>? Failed;
    public event Action<int>? AudioLevelChanged;

    // Kayıt başlatmadan bir mikrofon aygıtı olup olmadığına bakar
    public void CheckMicrophone()
    {
        if (WaveInEvent.DeviceCount == 0)
            throw new InvalidOperationException("Bilgisayarda kullanılabilir bir mikrofon bulunamadı.");
    }

    // Arayüz iş parçacığından çağrılmalıdır
    public void Start(SpeechLanguage language)
    {
        if (IsListening) return;

        CheckMicrophone();
        Model model = GetModel(language);
        _uiContext = SynchronizationContext.Current
            ?? throw new InvalidOperationException("Dinleme arayüzden başlatılmalıdır.");

        var session = new Session
        {
            Recognizer = new VoskRecognizer(model, SampleRate),
            Microphone = new WaveInEvent
            {
                WaveFormat = new WaveFormat(SampleRate, 16, 1), // 16 kHz, 16 bit, tek kanal
                BufferMilliseconds = 100
            }
        };
        session.Microphone.DataAvailable += (_, e) => ProcessAudio(session, e.Buffer, e.BytesRecorded);
        session.Microphone.RecordingStopped += (_, e) => OnRecordingStopped(session, e.Exception);

        try
        {
            session.Microphone.StartRecording();
        }
        catch
        {
            Close(session);
            throw;
        }

        _session = session;
        LanguageName = language.Name;
    }

    public void Stop()
    {
        if (_session is null) return;

        Session session = _session;
        _session = null;

        string lastWords;
        lock (session)
        {
            // Henüz yazılmamış son sözcükler alınır
            lastWords = ReadText(session.Recognizer.FinalResult());
        }
        Close(session);

        if (lastWords.Length > 0) TextRecognized?.Invoke(lastWords);
    }

    // Ses verisi arka plan iş parçacığında gelir
    private void ProcessAudio(Session session, byte[] buffer, int length)
    {
        string text = "";
        lock (session)
        {
            if (session.Closed) return;
            if (session.Recognizer.AcceptWaveform(buffer, length))
                text = ReadText(session.Recognizer.Result());
        }
        int level = CalculateLevel(buffer, length);

        // Arayüz yalnızca kendi iş parçacığında güncellenir
        _uiContext?.Post(_ =>
        {
            if (_session != session) return;
            AudioLevelChanged?.Invoke(level);
            if (text.Length > 0) TextRecognized?.Invoke(text);
        }, null);
    }

    private void OnRecordingStopped(Session session, Exception? error)
    {
        _uiContext?.Post(_ =>
        {
            if (_session != session) return; // kullanıcı zaten durdurdu
            Stop();
            Failed?.Invoke(error ?? new InvalidOperationException("Dinleme beklenmedik şekilde sona erdi."));
        }, null);
    }

    private Model GetModel(SpeechLanguage language)
    {
        if (_models.TryGetValue(language.ModelFolder, out Model? cached)) return cached;

        string folder = Path.Combine(AppContext.BaseDirectory, "models", language.ModelFolder);
        string path = FindModelRoot(folder) ?? throw new ModelNotFoundException(language, folder);

        Vosk.Vosk.SetLogLevel(-1);
        var model = new Model(path);
        _models[language.ModelFolder] = model;
        return model;
    }

    // Zip açılırken iç içe aynı adlı klasör oluşsa da model bulunur
    private static string? FindModelRoot(string folder)
    {
        if (!Directory.Exists(folder)) return null;

        string? file = Directory.EnumerateFiles(folder, "final.mdl", SearchOption.AllDirectories).FirstOrDefault();
        if (file is null) return null;

        DirectoryInfo parent = new FileInfo(file).Directory!;
        return parent.Name == "am" ? parent.Parent!.FullName : parent.FullName;
    }

    // Vosk sonucu {"text": "..."} biçiminde JSON döndürür
    private static string ReadText(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("text", out JsonElement text)
            ? text.GetString() ?? ""
            : "";
    }

    // En yüksek ses örneğinden 0 - 100 arası seviye
    private static int CalculateLevel(byte[] buffer, int length)
    {
        int peak = 0;
        for (int i = 0; i + 1 < length; i += 2)
            peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(buffer, i)));
        return (int)(Math.Sqrt(peak / 32768.0) * 100);
    }

    private static void Close(Session session)
    {
        lock (session)
        {
            if (session.Closed) return;
            session.Closed = true;
            session.Recognizer.Dispose();
        }
        session.Microphone.Dispose(); // kaydı durdurur ve mikrofonu serbest bırakır
    }

    public void Dispose()
    {
        Stop();
        foreach (Model model in _models.Values) model.Dispose();
        _models.Clear();
    }
}
