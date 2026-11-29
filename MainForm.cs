using System.ComponentModel;
using System.Diagnostics;

namespace SpeechApp;

public class MainForm : Form
{
    private readonly TextToSpeechService _tts = new();
    private readonly SpeechToTextService _stt = new();
    private bool _micAllowed; // kullanıcının bu oturum için verdiği onay

    private readonly TextBox _ttsInput = CreateTextArea("Okunacak metni buraya yazın...");
    private readonly Button _speakButton = KilimTheme.CreateButton("Başlat", KilimTheme.Green);
    private readonly Button _pauseButton = KilimTheme.CreateButton("Duraklat", KilimTheme.Indigo);
    private readonly Button _stopSpeakButton = KilimTheme.CreateButton("Durdur", KilimTheme.Red);
    private readonly Button _clearTtsButton = KilimTheme.CreateButton("Temizle", KilimTheme.Brown);

    private readonly TextBox _sttOutput = CreateTextArea("Tanınan konuşma burada görünür...");
    private readonly Button _listenButton = KilimTheme.CreateButton("Dinlemeyi Başlat", KilimTheme.Green);
    private readonly Button _stopListenButton = KilimTheme.CreateButton("Dinlemeyi Durdur", KilimTheme.Red);
    private readonly Button _clearSttButton = KilimTheme.CreateButton("Temizle", KilimTheme.Brown);
    private readonly Button _permissionButton = KilimTheme.CreateButton("Mikrofon İzni", KilimTheme.Indigo);
    private readonly Label _micLabel = CreateInfoLabel("Mikrofon: izin bekleniyor");
    private readonly MicLevelBar _levelBar = new();
    private readonly ComboBox _languageBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };

    private readonly Label _statusLabel = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White,
        Font = new Font("Segoe UI", 11, FontStyle.Bold), Margin = new Padding(20, 0, 20, 8)
    };

    public MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Katip";
        ClientSize = new Size(920, 620);
        MinimumSize = new Size(780, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = KilimTheme.Cream;
        Font = new Font("Segoe UI", 10);

        _languageBox.Items.AddRange(SpeechLanguage.All);
        _languageBox.SelectedIndex = 0; // varsayılan dil Türkçe

        var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(10) };
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        cards.Controls.Add(CreateSection("Metinden Sese", CreateInfoLabel("Metni yazın ve Başlat'a basın."),
            _ttsInput, null,
            _speakButton, _pauseButton, _stopSpeakButton, _clearTtsButton), 0, 0);
        cards.Controls.Add(CreateSection("Sesten Metne", CreateLanguageRow(),
            _sttOutput, _levelBar,
            _listenButton, _stopListenButton, _permissionButton, _clearSttButton), 1, 0);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.Controls.Add(new KilimBand("Katip"), 0, 0);
        layout.Controls.Add(cards, 0, 1);
        layout.Controls.Add(_statusLabel, 0, 2);
        layout.Controls.Add(new KilimBand(), 0, 3);

        Controls.Add(layout);
        ResumeLayout(false);
        PerformLayout();

        _speakButton.Click += (_, _) => StartSpeaking();
        _pauseButton.Click += (_, _) => TogglePause();
        _stopSpeakButton.Click += (_, _) => StopSpeaking();
        _clearTtsButton.Click += (_, _) => { StopSpeaking(); _ttsInput.Clear(); };
        _listenButton.Click += (_, _) => StartListening();
        _stopListenButton.Click += (_, _) => StopListening();
        _clearSttButton.Click += (_, _) => _sttOutput.Clear();
        _permissionButton.Click += (_, _) => RequestMicrophonePermission();

        _tts.Finished += OnSpeakingFinished;
        _stt.TextRecognized += text => _sttOutput.AppendText(text + " ");
        _stt.AudioLevelChanged += level => _levelBar.SetLevel(level);
        _stt.Failed += error =>
        {
            UpdateState();
            ShowError("Konuşma tanıma durdu", error);
        };
        // Açılışta mikrofon izni istenir
        Shown += (_, _) => RequestMicrophonePermission();
        FormClosed += (_, _) => { _tts.Dispose(); _stt.Dispose(); };

        UpdateState();
    }

    private void RequestMicrophonePermission()
    {
        DialogResult answer = MessageBox.Show(this,
            "Konuşmanızı metne dönüştürebilmek için uygulamanın mikrofonu kullanması gerekiyor.\n\n" +
            "Mikrofon yalnızca 'Dinlemeyi Başlat' dedikten sonra dinleme yapar. " +
            "Uygulama ses kaydını dosyaya kaydetmez.\n\nMikrofon kullanımına izin veriyor musunuz?",
            "Mikrofon İzni", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        _micAllowed = answer == DialogResult.Yes;
        if (!_micAllowed)
        {
            _stt.Stop();
            _micLabel.Text = "Mikrofon: izin verilmedi";
            UpdateState();
            return;
        }

        try
        {
            _stt.CheckMicrophone();
            _micLabel.Text = "Onay verildi, mikrofon bulundu";
        }
        catch (Exception ex)
        {
            _micLabel.Text = "Mikrofon: erişilemiyor";
            OfferSettings(ex);
        }
        UpdateState();
    }

    private void OfferSettings(Exception error)
    {
        DialogResult answer = MessageBox.Show(this,
            "Mikrofona veya konuşma tanıma altyapısına erişilemedi. Mikrofon bağlantısını ve " +
            $"Windows mikrofon iznini kontrol edin.\n\nAyrıntı: {error.Message}" +
            "\n\nWindows mikrofon ayarları açılsın mı?",
            "Mikrofon Hatası", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:privacy-microphone") { UseShellExecute = true });
        }
        catch (Win32Exception ex)
        {
            ShowError("Ayarlar açılamadı. Windows Ayarları'ndan mikrofon gizlilik bölümünü açın", ex);
        }
    }

    private void StartSpeaking()
    {
        if (string.IsNullOrWhiteSpace(_ttsInput.Text))
        {
            MessageBox.Show(this, "Lütfen okunacak metni yazın.", "Bilgi");
            return;
        }

        try
        {
            // Bilgisayarın kendi sesi mikrofona yazılmasın
            _stt.Stop();
            _tts.Speak(_ttsInput.Text);
        }
        catch (Exception ex)
        {
            ShowError("Metin okunamadı. Ses çıkış aygıtını kontrol edin", ex);
        }
        UpdateState();
    }

    private void TogglePause()
    {
        _tts.TogglePause();
        UpdateState();
    }

    private void StopSpeaking()
    {
        _tts.Stop();
        UpdateState();
    }

    private void StartListening()
    {
        // İzin verilmediyse mikrofon açılmaz, önce tekrar sorulur
        if (!_micAllowed) RequestMicrophonePermission();
        if (!_micAllowed) return;

        try
        {
            _tts.Stop();
            var language = (SpeechLanguage)_languageBox.SelectedItem!;
            // Model ilk kullanımda yüklenirken bekleme imleci gösterilir
            UseWaitCursor = true;
            SetStatus($"{language.Name} modeli yükleniyor...", KilimTheme.Brown);
            _statusLabel.Refresh();
            _stt.Start(language);
            _micLabel.Text = "Konuşabilirsiniz";
        }
        catch (ModelNotFoundException ex)
        {
            _micLabel.Text = "Dil modeli eksik";
            MessageBox.Show(this, ex.Message, "Dil Modeli Eksik", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            _micLabel.Text = "Dinleme başlatılamadı";
            OfferSettings(ex);
        }
        finally
        {
            UseWaitCursor = false;
        }
        UpdateState();
    }

    private void StopListening()
    {
        _stt.Stop();
        _micLabel.Text = "Mikrofon: dinleme durduruldu";
        UpdateState();
    }

    private void OnSpeakingFinished(Exception? error)
    {
        if (IsDisposed) return;
        UpdateState();
        if (error is not null) ShowError("Okuma sırasında hata oluştu", error);
    }

    // Aktif işlemi durum çubuğunda ve düğmelerde gösterir
    private void UpdateState()
    {
        if (_stt.IsListening)
            SetStatus($"Dinleniyor ({_stt.LanguageName})", KilimTheme.Red);
        else if (_tts.IsPaused)
            SetStatus("Okuma duraklatıldı", KilimTheme.Brown);
        else if (_tts.IsSpeaking)
            SetStatus("Metin okunuyor", KilimTheme.Green);
        else
            SetStatus("Hazır", KilimTheme.Indigo);

        if (!_stt.IsListening) _levelBar.SetLevel(0);

        _pauseButton.Text = _tts.IsPaused ? "Devam Et" : "Duraklat";
        _pauseButton.Enabled = _stopSpeakButton.Enabled = _tts.IsSpeaking;
        _listenButton.Enabled = !_stt.IsListening;
        _stopListenButton.Enabled = _stt.IsListening;
        _permissionButton.Enabled = !_stt.IsListening;
        _languageBox.Enabled = !_stt.IsListening; // dil dinleme sırasında değiştirilemez
    }

    private void SetStatus(string text, Color color)
    {
        _statusLabel.Text = text;
        _statusLabel.BackColor = color;
    }

    private void ShowError(string message, Exception ex) =>
        MessageBox.Show(this, $"{message}.\n\nAyrıntı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private static TextBox CreateTextArea(string placeholder) => new()
    {
        Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical,
        PlaceholderText = placeholder, BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.White, ForeColor = KilimTheme.Brown, Font = new Font("Segoe UI", 12)
    };

    private static Label CreateInfoLabel(string text) => new()
    {
        Text = text, Dock = DockStyle.Fill, ForeColor = KilimTheme.Indigo,
        TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true
    };

    // Dil seçimi ve mikrofon durumu yan yana
    private Control CreateLanguageRow()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        row.Controls.Add(_languageBox, 0, 0);
        row.Controls.Add(_micLabel, 1, 0);
        return row;
    }

    // Başlık, bilgi satırı, metin alanı, ses seviyesi ve 2x2 düğmeler
    private static KilimCard CreateSection(string title, Control info, TextBox textBox, Control? levelBar,
        params Button[] buttons)
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = KilimTheme.Paper };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));

        var heading = new Label
        {
            Text = title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = KilimTheme.Red, Font = new Font("Georgia", 14, FontStyle.Bold)
        };

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
        for (int i = 0; i < 2; i++)
        {
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        }
        grid.Controls.AddRange(buttons);

        table.Controls.Add(heading, 0, 0);
        table.Controls.Add(info, 0, 1);
        table.Controls.Add(textBox, 0, 2);
        if (levelBar is not null) table.Controls.Add(levelBar, 0, 3);
        table.Controls.Add(grid, 0, 4);

        var card = new KilimCard();
        card.Controls.Add(table);
        return card;
    }
}
