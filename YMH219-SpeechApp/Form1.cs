namespace YMH219_SpeechApp;

public partial class Form1 : Form
{
    private readonly SpeechSpeaker _speaker;
    private readonly SpeechListener _listener;

    // Arayüz kontrolleri (BuildUi içinde oluşturulur)
    private Label lblActive = null!;
    private TextBox txtInput = null!;
    private Button btnSpeak = null!;
    private Button btnPause = null!;
    private Button btnStop = null!;
    private Button btnClear = null!;
    private ComboBox cmbVoice = null!;
    private TrackBar trackRate = null!;
    private Label lblRateValue = null!;
    private ComboBox cmbLanguage = null!;
    private Button btnListen = null!;
    private Button btnStopListen = null!;
    private ProgressBar progressMic = null!;
    private ListBox lstTranscript = null!;
    private Button btnSaveTxt = null!;
    private Button btnClearList = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();

        // Arayüz iş parçacığında oluşturulmalı: olaylar buraya taşınır
        _speaker = new SpeechSpeaker();
        _listener = new SpeechListener();

        // Sınıflardan gelen olayları dinle
        _speaker.StateChanged += OnSpeakerStateChanged;
        _speaker.ErrorOccurred += OnSpeakerError;
        _listener.TextRecognized += OnTextRecognized;
        _listener.ListeningChanged += OnListeningChanged;
        _listener.LevelChanged += OnLevelChanged;
        _listener.ErrorOccurred += OnListenerError;

        LoadVoices();
        LoadLanguages();

        // Düğme ve pencere olayları
        btnSpeak.Click += btnSpeak_Click;
        btnPause.Click += btnPause_Click;
        btnStop.Click += btnStop_Click;
        btnClear.Click += btnClear_Click;
        cmbVoice.SelectedIndexChanged += cmbVoice_SelectedIndexChanged;
        trackRate.Scroll += trackRate_Scroll;
        btnListen.Click += btnListen_Click;
        btnStopListen.Click += btnStopListen_Click;
        btnSaveTxt.Click += btnSaveTxt_Click;
        btnClearList.Click += btnClearList_Click;
        FormClosing += Form1_FormClosing;

        UpdateUiState();
    }

    /// <summary>Bütün kontrolleri oluşturup forma yerleştirir.</summary>
    private void BuildUi()
    {
        Text = "YMH219 Speech-to-Text / Text-to-Speech";
        ClientSize = new Size(760, 570);
        MinimumSize = new Size(640, 560);
        StartPosition = FormStartPosition.CenterScreen;

        AnchorStyles wide = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        AnchorStyles all = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        // Üst şerit: hangi işlem aktif?
        lblActive = new Label
        {
            Location = new Point(12, 10),
            Size = new Size(736, 32),
            Anchor = wide,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 11F, FontStyle.Bold)
        };

        // ----- Text-to-Speech bölümü -----
        GroupBox grpTts = new GroupBox
        {
            Text = "Metni Sesli Oku (Text-to-Speech)",
            Location = new Point(12, 50),
            Size = new Size(736, 215),
            Anchor = wide
        };

        txtInput = new TextBox
        {
            Location = new Point(10, 22),
            Size = new Size(716, 90),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Anchor = wide,
            Text = "Merhaba, bu bir sesli okuma denemesidir."
        };
        btnSpeak = new Button { Text = "Başlat", Location = new Point(10, 122), Size = new Size(100, 30) };
        btnPause = new Button { Text = "Duraklat", Location = new Point(118, 122), Size = new Size(100, 30) };
        btnStop = new Button { Text = "Durdur", Location = new Point(226, 122), Size = new Size(100, 30) };
        btnClear = new Button { Text = "Temizle", Location = new Point(334, 122), Size = new Size(100, 30) };

        Label lblVoice = new Label { Text = "Ses:", AutoSize = true, Location = new Point(10, 172) };
        cmbVoice = new ComboBox { Location = new Point(50, 168), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        Label lblRate = new Label { Text = "Hız:", AutoSize = true, Location = new Point(375, 172) };
        trackRate = new TrackBar
        {
            Location = new Point(410, 162),
            Size = new Size(210, 45),
            Minimum = -10,
            Maximum = 10,
            Value = 0,
            TickFrequency = 5
        };
        lblRateValue = new Label { Text = "0 (normal)", AutoSize = true, Location = new Point(628, 172) };

        grpTts.Controls.AddRange(new Control[]
        {
            txtInput, btnSpeak, btnPause, btnStop, btnClear,
            lblVoice, cmbVoice, lblRate, trackRate, lblRateValue
        });

        // ----- Speech-to-Text bölümü -----
        GroupBox grpStt = new GroupBox
        {
            Text = "Konuşmayı Metne Çevir (Speech-to-Text)",
            Location = new Point(12, 273),
            Size = new Size(736, 285),
            Anchor = all
        };

        Label lblLang = new Label { Text = "Dil:", AutoSize = true, Location = new Point(10, 32) };
        cmbLanguage = new ComboBox { Location = new Point(45, 28), Width = 330, DropDownStyle = ComboBoxStyle.DropDownList };
        btnListen = new Button { Text = "Dinlemeyi Başlat", Location = new Point(385, 25), Size = new Size(150, 30) };
        btnStopListen = new Button { Text = "Dinlemeyi Durdur", Location = new Point(543, 25), Size = new Size(150, 30) };
        Label lblMic = new Label { Text = "Mikrofon:", AutoSize = true, Location = new Point(10, 68) };
        progressMic = new ProgressBar { Location = new Point(100, 66), Size = new Size(250, 18), Minimum = 0, Maximum = 100 };

        lstTranscript = new ListBox
        {
            Location = new Point(10, 95),
            Size = new Size(716, 140),
            Anchor = all,
            HorizontalScrollbar = true,
            IntegralHeight = false
        };
        btnSaveTxt = new Button
        {
            Text = "Metni .txt Olarak Kaydet",
            Location = new Point(10, 245),
            Size = new Size(190, 30),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        btnClearList = new Button
        {
            Text = "Listeyi Temizle",
            Location = new Point(208, 245),
            Size = new Size(130, 30),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        grpStt.Controls.AddRange(new Control[]
        {
            lblLang, cmbLanguage, btnListen, btnStopListen,
            lblMic, progressMic, lstTranscript, btnSaveTxt, btnClearList
        });

        Controls.AddRange(new Control[] { lblActive, grpTts, grpStt });
    }

    // ---------- Listeleri doldur ----------
    private void LoadVoices()
    {
        foreach (VoiceOption voice in _speaker.GetVoices())
        {
            cmbVoice.Items.Add(voice);
        }

        if (cmbVoice.Items.Count == 0)
        {
            cmbVoice.Enabled = false;   // Yüklü ses yok
            return;
        }

        // Varsayılan (varsa Türkçe) sesi seçili göster
        int index = 0;
        for (int i = 0; i < cmbVoice.Items.Count; i++)
        {
            if (cmbVoice.Items[i] is VoiceOption v && v.Name == _speaker.CurrentVoiceName)
            {
                index = i;
            }
        }

        cmbVoice.SelectedIndex = index;
    }

    private void LoadLanguages()
    {
        foreach (RecognizerOption language in SpeechListener.GetLanguages())
        {
            cmbLanguage.Items.Add(language);
        }

        if (cmbLanguage.Items.Count > 0)
        {
            cmbLanguage.SelectedIndex = 0;   // Türkçe varsa o, yoksa İngilizce önde
        }
        else
        {
            cmbLanguage.Enabled = false;
            lstTranscript.Items.Add("Uyarı: Bu bilgisayarda konuşma tanıma dili yüklü değil. " +
                "Windows Ayarları → Zaman ve dil → Dil ve bölge bölümünden bir dil ekle.");
        }
    }

    // ---------- Text-to-Speech düğmeleri ----------
    private void btnSpeak_Click(object? sender, EventArgs e)
    {
        if (!_speaker.TrySpeak(txtInput.Text, out string error))
        {
            MessageBox.Show(error, "Okuma hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtInput.Focus();
        }
    }

    private void btnPause_Click(object? sender, EventArgs e)
    {
        // Aynı düğme hem duraklatır hem devam ettirir
        if (_speaker.State == SpeakerState.Speaking)
        {
            _speaker.Pause();
        }
        else if (_speaker.State == SpeakerState.Paused)
        {
            _speaker.Resume();
        }
    }

    private void btnStop_Click(object? sender, EventArgs e)
    {
        _speaker.Stop();
    }

    private void btnClear_Click(object? sender, EventArgs e)
    {
        _speaker.Stop();
        txtInput.Clear();
        txtInput.Focus();
    }

    private void cmbVoice_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cmbVoice.SelectedItem is VoiceOption voice && !_speaker.TrySetVoice(voice.Name, out string error))
        {
            MessageBox.Show(error, "Ses seçilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void trackRate_Scroll(object? sender, EventArgs e)
    {
        _speaker.Rate = trackRate.Value;
        lblRateValue.Text = trackRate.Value == 0 ? "0 (normal)" : trackRate.Value.ToString();
    }

    // ---------- Speech-to-Text düğmeleri ----------
    private void btnListen_Click(object? sender, EventArgs e)
    {
        string culture = cmbLanguage.SelectedItem is RecognizerOption option ? option.CultureName : string.Empty;

        if (!_listener.TryStart(culture, out string error))
        {
            MessageBox.Show(error, "Mikrofon / konuşma tanıma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnStopListen_Click(object? sender, EventArgs e)
    {
        _listener.Stop();
    }

    private void btnClearList_Click(object? sender, EventArgs e)
    {
        lstTranscript.Items.Clear();
    }

    private void btnSaveTxt_Click(object? sender, EventArgs e)
    {
        List<RecognitionItem> items = lstTranscript.Items.OfType<RecognitionItem>().ToList();
        if (items.Count == 0)
        {
            MessageBox.Show("Kaydedilecek metin yok. Önce mikrofona konuşup bir şeyler tanıt.",
                "Kaydedilecek metin yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using SaveFileDialog dialog = new SaveFileDialog
        {
            Title = "Metni kaydet",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"konusma-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (TranscriptStorage.TrySave(dialog.FileName, items, out string error))
        {
            MessageBox.Show("Kaydedildi:\n" + dialog.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show(error, "Kaydetme hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _listener.Dispose();   // Mikrofonu ve konuşma motorunu serbest bırak
        _speaker.Dispose();
    }

    // ---------- Sınıflardan gelen olaylar ----------
    private void OnSpeakerStateChanged(SpeakerState state)
    {
        UpdateUiState();
    }

    private void OnSpeakerError(string message)
    {
        MessageBox.Show(message, "Okuma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void OnTextRecognized(RecognitionItem item)
    {
        lstTranscript.Items.Add(item);
        lstTranscript.TopIndex = lstTranscript.Items.Count - 1;   // Hep en son satırı göster
    }

    private void OnListeningChanged(bool listening)
    {
        if (!listening)
        {
            progressMic.Value = 0;
        }

        UpdateUiState();
    }

    private void OnLevelChanged(int level)
    {
        progressMic.Value = Math.Clamp(level, 0, 100);
    }

    private void OnListenerError(string message)
    {
        MessageBox.Show(message, "Mikrofon uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    // ---------- Görünüm ----------
    /// <summary>Durumlara göre düğmeleri ve üstteki "aktif işlem" şeridini ayarlar.</summary>
    private void UpdateUiState()
    {
        if (IsDisposed)
        {
            return;
        }

        SpeakerState speakState = _speaker.State;
        bool listening = _listener.IsListening;
        bool speaking = speakState != SpeakerState.Idle;

        // Aynı anda hem okuma hem dinleme olmasın (mikrofon hoparlörü duymasın)
        btnSpeak.Enabled = !listening;
        btnPause.Enabled = speaking;
        btnPause.Text = speakState == SpeakerState.Paused ? "Devam Et" : "Duraklat";
        btnStop.Enabled = speaking;

        btnListen.Enabled = !listening && !speaking;
        btnStopListen.Enabled = listening;
        cmbLanguage.Enabled = !listening && cmbLanguage.Items.Count > 0;

        // Üst şerit: şu an hangi işlem aktif?
        if (listening)
        {
            SetBanner("Aktif işlem: Mikrofon dinleniyor (" + cmbLanguage.Text + ")", Color.RoyalBlue, Color.White);
        }
        else if (speakState == SpeakerState.Speaking)
        {
            SetBanner("Aktif işlem: Metin okunuyor", Color.SeaGreen, Color.White);
        }
        else if (speakState == SpeakerState.Paused)
        {
            SetBanner("Aktif işlem: Okuma duraklatıldı", Color.DarkOrange, Color.White);
        }
        else
        {
            SetBanner("Aktif işlem: Yok (boşta)", Color.Gainsboro, Color.DimGray);
        }
    }

    private void SetBanner(string text, Color background, Color foreground)
    {
        lblActive.Text = text;
        lblActive.BackColor = background;
        lblActive.ForeColor = foreground;
    }
}