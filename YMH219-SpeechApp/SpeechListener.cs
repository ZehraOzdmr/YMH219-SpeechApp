using System.Speech.Recognition;

namespace YMH219_SpeechApp;

/// <summary>Dil seçim kutusunda gösterilecek bir konuşma tanıma dili.</summary>
public record RecognizerOption(string CultureName, string DisplayName)
{
    public override string ToString() => $"{DisplayName} ({CultureName})";
}

/// <summary>Tanınan bir konuşma parçası: zaman, metin ve güven oranı (0-1).</summary>
public record RecognitionItem(DateTime Time, string Text, float Confidence)
{
    public override string ToString() => $"[{Time:HH:mm:ss}] {Text}  (güven: %{Confidence * 100:0})";
}

/// <summary>
/// Mikrofondan konuşmayı metne çeviren sınıf (Speech-to-Text). Windows'un konuşma tanıma motorunu sarar.
/// Arayüz kütüphaneyi bilmez, sadece bu sınıfı kullanır ve olaylarını dinler.
/// Not: Bu sınıf arayüz iş parçacığında (Form1 yapıcısında) oluşturulmalıdır,
/// çünkü tanıma olayları arka plan iş parçacığından gelir ve arayüze taşınması gerekir.
/// </summary>
public class SpeechListener : IDisposable
{
    private SpeechRecognitionEngine? _engine;
    private readonly SynchronizationContext? _uiContext;
    private bool _noSignalReported;

    /// <summary>Şu an dinliyor mu?</summary>
    public bool IsListening { get; private set; }

    /// <summary>Konuşma metne çevrildi.</summary>
    public event Action<RecognitionItem>? TextRecognized;

    /// <summary>Dinleme başladı (true) veya durdu (false).</summary>
    public event Action<bool>? ListeningChanged;

    /// <summary>Mikrofon ses seviyesi değişti (0-100).</summary>
    public event Action<int>? LevelChanged;

    /// <summary>Bir hata oluştu (mikrofon sorunu, tanıma motoru hatası vb.).</summary>
    public event Action<string>? ErrorOccurred;

    public SpeechListener()
    {
        _uiContext = SynchronizationContext.Current;   // Olayları arayüz iş parçacığına taşımak için
    }

    // ---------- Dil listesi ----------
    /// <summary>Bu bilgisayarda yüklü konuşma tanıma dilleri (Türkçe ve İngilizce öne alınır).</summary>
    public static IReadOnlyList<RecognizerOption> GetLanguages()
    {
        try
        {
            return SpeechRecognitionEngine.InstalledRecognizers()
                .OrderBy(LanguagePriority)
                .Select(r => new RecognizerOption(r.Culture.Name, r.Culture.DisplayName))
                .ToList();
        }
        catch (Exception)
        {
            // Tanıyıcı bilgisi okunamadıysa liste boş sayılır; TryStart anlaşılır bir hata verir
            return new List<RecognizerOption>();
        }
    }

    // ---------- Dinlemeyi başlat / durdur ----------
    /// <summary>Verilen dilde mikrofonu dinlemeye başlar. Olmazsa false döner ve sebebi errorMessage'a yazar.</summary>
    public bool TryStart(string cultureName, out string errorMessage)
    {
        errorMessage = string.Empty;

        if (IsListening)
        {
            return true;
        }

        RecognizerInfo? info = FindRecognizer(cultureName);
        if (info == null)
        {
            errorMessage =
                "Bu bilgisayarda konuşma tanıma dili bulunamadı.\n\n" +
                "Windows Ayarları → Zaman ve dil → Dil ve bölge bölümünden bir dil ekle (örn. İngilizce (Amerika Birleşik Devletleri)) " +
                "ve dil özelliklerinde \"Konuşma tanıma\"nın yüklü olduğundan emin ol.";
            return false;
        }

        SpeechRecognitionEngine? engine = null;
        try
        {
            engine = new SpeechRecognitionEngine(info);
            engine.LoadGrammar(new DictationGrammar());   // Serbest konuşma (dikte) modu
            engine.SetInputToDefaultAudioDevice();        // Mikrofon yoksa burada hata verir

            engine.SpeechRecognized += OnSpeechRecognized;
            engine.AudioLevelUpdated += OnAudioLevelUpdated;
            engine.AudioSignalProblemOccurred += OnAudioSignalProblem;
            engine.RecognizeCompleted += OnRecognizeCompleted;

            engine.RecognizeAsync(RecognizeMode.Multiple);   // Sürekli dinle, arayüzü dondurma
        }
        catch (Exception ex)
        {
            // Konuşma motoru çeşitli hata türleri fırlatabilir (mikrofon yok, motor bozuk vb.)
            engine?.Dispose();
            errorMessage =
                "Mikrofon dinlenemedi. Mikrofonun takılı olduğunu ve Windows Ayarları → Gizlilik ve güvenlik → Mikrofon " +
                "bölümünde mikrofon erişiminin açık olduğunu kontrol et.\n\nDetay: " + ex.Message;
            return false;
        }

        _engine = engine;
        _noSignalReported = false;
        SetListening(true);
        return true;
    }

    /// <summary>Dinlemeyi durdurur ve kaynakları serbest bırakır.</summary>
    public void Stop()
    {
        SpeechRecognitionEngine? engine = _engine;
        if (engine == null)
        {
            return;
        }

        _engine = null;

        // Önce olay bağlantılarını kes, sonra durdur: durduktan sonra gecikmiş olay gelmesin
        engine.SpeechRecognized -= OnSpeechRecognized;
        engine.AudioLevelUpdated -= OnAudioLevelUpdated;
        engine.AudioSignalProblemOccurred -= OnAudioSignalProblem;
        engine.RecognizeCompleted -= OnRecognizeCompleted;

        try
        {
            engine.RecognizeAsyncCancel();
        }
        catch (InvalidOperationException)
        {
            // Zaten durmuş
        }

        engine.Dispose();
        SetListening(false);
    }

    public void Dispose()
    {
        Stop();
    }

    // ---------- Tanıma motoru olayları (arka plan iş parçacığından gelir) ----------
    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        RecognitionItem item = new RecognitionItem(DateTime.Now, e.Result.Text, e.Result.Confidence);
        RaiseOnUiThread(() =>
        {
            if (IsListening)
            {
                TextRecognized?.Invoke(item);
            }
        });
    }

    private void OnAudioLevelUpdated(object? sender, AudioLevelUpdatedEventArgs e)
    {
        int level = e.AudioLevel;
        RaiseOnUiThread(() =>
        {
            if (IsListening)
            {
                LevelChanged?.Invoke(level);
            }
        });
    }

    private void OnAudioSignalProblem(object? sender, AudioSignalProblemOccurredEventArgs e)
    {
        if (e.AudioSignalProblem != AudioSignalProblem.NoSignal)
        {
            return;
        }

        RaiseOnUiThread(() =>
        {
            if (IsListening && !_noSignalReported)
            {
                _noSignalReported = true;   // Aynı uyarıyı tekrar tekrar gösterme
                ErrorOccurred?.Invoke(
                    "Mikrofondan ses gelmiyor. Mikrofon kapalı olabilir veya Windows'ta masaüstü uygulamalarının " +
                    "mikrofona erişimi kapalı olabilir (Ayarlar → Gizlilik ve güvenlik → Mikrofon).");
            }
        });
    }

    private void OnRecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
    {
        if (e.Error == null)
        {
            return;
        }

        string message = "Konuşma tanıma beklenmedik şekilde durdu: " + e.Error.Message;
        RaiseOnUiThread(() =>
        {
            if (IsListening)
            {
                Stop();
                ErrorOccurred?.Invoke(message);
            }
        });
    }

    // ---------- Yardımcılar ----------
    private void SetListening(bool value)
    {
        IsListening = value;
        ListeningChanged?.Invoke(value);
    }

    private static RecognizerInfo? FindRecognizer(string cultureName)
    {
        try
        {
            return SpeechRecognitionEngine.InstalledRecognizers()
                .FirstOrDefault(r => r.Culture.Name == cultureName);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static int LanguagePriority(RecognizerInfo info)
    {
        return info.Culture.TwoLetterISOLanguageName switch
        {
            "tr" => 0,
            "en" => 1,
            _ => 2
        };
    }

    /// <summary>Verilen işi arayüz iş parçacığında çalıştırır (olaylar arka plandan gelir).</summary>
    private void RaiseOnUiThread(Action action)
    {
        if (_uiContext != null)
        {
            _uiContext.Post(_ => action(), null);
        }
        else
        {
            action();
        }
    }
}