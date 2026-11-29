using System.Speech.Synthesis;

namespace YMH219_SpeechApp;

/// <summary>Okuyucunun anlık durumu.</summary>
public enum SpeakerState
{
    Idle,       // Boşta
    Speaking,   // Okuyor
    Paused      // Duraklatıldı
}

/// <summary>Ses seçim kutusunda gösterilecek bir ses (ad ve dil).</summary>
public record VoiceOption(string Name, string Culture)
{
    public override string ToString() => $"{Name} ({Culture})";
}

/// <summary>
/// Metni sesli okuyan sınıf (Text-to-Speech). Windows'un konuşma motorunu (System.Speech) sarar.
/// Arayüz kütüphaneyi bilmez, sadece bu sınıfı kullanır ve olaylarını dinler.
/// Not: Bu sınıf arayüz iş parçacığında (Form1 yapıcısında) oluşturulmalıdır,
/// böylece olaylar arayüz iş parçacığına taşınır.
/// </summary>
public class SpeechSpeaker : IDisposable
{
    private readonly SpeechSynthesizer _synth = new SpeechSynthesizer();
    private readonly SynchronizationContext? _uiContext;

    /// <summary>Okuyucunun şu anki durumu.</summary>
    public SpeakerState State { get; private set; } = SpeakerState.Idle;

    /// <summary>Durum değişti (okumaya başladı, duraklatıldı, bitti...).</summary>
    public event Action<SpeakerState>? StateChanged;

    /// <summary>Okuma sırasında bir hata oluştu.</summary>
    public event Action<string>? ErrorOccurred;

    public SpeechSpeaker()
    {
        _uiContext = SynchronizationContext.Current;   // Olayları arayüz iş parçacığına taşımak için

        _synth.StateChanged += OnSynthStateChanged;
        _synth.SpeakCompleted += OnSpeakCompleted;

        SelectTurkishVoiceIfAvailable();
    }

    // ---------- Ses ve hız ----------
    /// <summary>Sistemde yüklü ve kullanılabilir seslerin listesi.</summary>
    public IReadOnlyList<VoiceOption> GetVoices()
    {
        return _synth.GetInstalledVoices()
            .Where(v => v.Enabled)
            .Select(v => new VoiceOption(v.VoiceInfo.Name, v.VoiceInfo.Culture.Name))
            .ToList();
    }

    /// <summary>Şu an seçili sesin adı.</summary>
    public string CurrentVoiceName => _synth.Voice.Name;

    /// <summary>Konuşma hızı: -10 (yavaş) ile 10 (hızlı) arası, 0 normal.</summary>
    public int Rate
    {
        get => _synth.Rate;
        set => _synth.Rate = Math.Clamp(value, -10, 10);
    }

    /// <summary>Adı verilen sesi seçer. Bulunamazsa false döner ve sebebi errorMessage'a yazar.</summary>
    public bool TrySetVoice(string voiceName, out string errorMessage)
    {
        try
        {
            _synth.SelectVoice(voiceName);
            errorMessage = string.Empty;
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            errorMessage = $"Ses seçilemedi: {ex.Message}";
            return false;
        }
    }

    // ---------- Okuma kontrolü ----------
    /// <summary>Metni okumaya başlar (arka planda, arayüzü dondurmaz).</summary>
    public bool TrySpeak(string text, out string errorMessage)
    {
        errorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(text))
        {
            errorMessage = "Okutulacak metin boş. Önce kutuya bir şeyler yaz.";
            return false;
        }

        try
        {
            Stop();                  // Önceki okuma varsa kes
            _synth.SpeakAsync(text);
            return true;
        }
        catch (Exception ex)
        {
            // Konuşma motoru çeşitli hata türleri fırlatabilir (ses aygıtı yok, motor bozuk vb.)
            errorMessage = "Metin okunamadı. Ses çıkış aygıtı bulunamıyor veya kullanılamıyor olabilir.\n\nDetay: " + ex.Message;
            return false;
        }
    }

    /// <summary>Okumayı duraklatır.</summary>
    public void Pause()
    {
        if (_synth.State == SynthesizerState.Speaking)
        {
            _synth.Pause();
        }
    }

    /// <summary>Duraklatılmış okumaya devam eder.</summary>
    public void Resume()
    {
        if (_synth.State == SynthesizerState.Paused)
        {
            _synth.Resume();
        }
    }

    /// <summary>Okumayı tamamen durdurur.</summary>
    public void Stop()
    {
        if (_synth.State == SynthesizerState.Paused)
        {
            _synth.Resume();   // Duraklatılmışken iptal etmeden önce devam ettir
        }

        _synth.SpeakAsyncCancelAll();
    }

    public void Dispose()
    {
        Stop();
        _synth.Dispose();
    }

    // ---------- Konuşma motoru olayları ----------
    private void OnSynthStateChanged(object? sender, StateChangedEventArgs e)
    {
        SpeakerState newState = e.State switch
        {
            SynthesizerState.Speaking => SpeakerState.Speaking,
            SynthesizerState.Paused => SpeakerState.Paused,
            _ => SpeakerState.Idle
        };

        RaiseOnUiThread(() =>
        {
            State = newState;
            StateChanged?.Invoke(newState);
        });
    }

    private void OnSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
    {
        if (e.Error != null)
        {
            string message = "Okuma sırasında hata oluştu: " + e.Error.Message;
            RaiseOnUiThread(() => ErrorOccurred?.Invoke(message));
        }
    }

    // ---------- Yardımcılar ----------
    /// <summary>Yüklüyse Türkçe bir sesi varsayılan yapar (örn. Microsoft Tolga).</summary>
    private void SelectTurkishVoiceIfAvailable()
    {
        InstalledVoice? turkish = _synth.GetInstalledVoices()
            .FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == "tr");

        if (turkish != null)
        {
            TrySetVoice(turkish.VoiceInfo.Name, out _);
        }
    }

    /// <summary>Verilen işi arayüz iş parçacığında çalıştırır (olaylar farklı iş parçacığından gelebilir).</summary>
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