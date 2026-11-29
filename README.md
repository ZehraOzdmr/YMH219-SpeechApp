# YMH219-SpeechApp

Windows Forms ile yazılmış, **metni sesli okuyan (Text-to-Speech)** ve **mikrofondan alınan konuşmayı metne çeviren (Speech-to-Text)** bir masaüstü uygulamasıdır. Proje, "Nesne Tabanlı Programlama (YMH219)" dersi ek uygulama ödevi olarak hazırlanmıştır.

## Kullanılan Teknolojiler

- C# ve .NET, Windows Forms (masaüstü arayüz)
- NuGet paketi: `System.Speech` (Windows konuşma motoru: `SpeechSynthesizer`, `SpeechRecognitionEngine`)
- Olaylar, `IDisposable` ile kaynak yönetimi, `SynchronizationContext` ile arayüz iş parçacığına geçiş
- Geliştirme ortamı: Visual Studio, sürüm kontrolü: Git / GitHub

## Kurulum ve Çalıştırma

1. Depoyu klonla veya ZIP olarak indirip aç.
2. Çözüm dosyasını (`YMH219-SpeechApp`) Visual Studio ile aç. NuGet paketleri otomatik geri yüklenir (internet bağlantısı gerekir).
3. `F5` ile çalıştır.
4. Gereksinimler:
   - Windows 10 veya 11 (`System.Speech` yalnızca Windows'ta çalışır)
   - Metni sesli okumak için ses çıkışı, konuşmayı metne çevirmek için mikrofon
   - Konuşma tanıma için Windows'ta en az bir tanıma dili yüklü olmalıdır: Ayarlar → Zaman ve dil → Dil ve bölge (örn. İngilizce (Amerika Birleşik Devletleri))
   - Türkçe ses (örn. Microsoft Tolga) yüklüyse okuma için otomatik seçilir

## Temel Özellikler

- **Text-to-Speech:** Metin kutusundaki metni sesli okutma. **Başlat**, **Duraklat / Devam Et**, **Durdur** ve **Temizle** düğmeleri. Ses seçimi ve konuşma hızı ayarı.
- **Speech-to-Text:** Mikrofondan alınan konuşmayı metne çevirme. Dil seçimi, mikrofon ses seviyesi göstergesi, zaman damgalı ve güven oranlı sonuç listesi, sonuçları `.txt` dosyasına kaydetme.
- **Aktif işlem şeridi:** Pencerenin üstünde hangi işlemin aktif olduğu (okuma, duraklatma, dinleme veya boşta) renkli olarak gösterilir.
- **Hata yönetimi:** Boş metin, ses aygıtı sorunu, mikrofon bulunamaması veya erişimin kapalı olması, yüklü konuşma tanıma dilinin olmaması ve dosya kaydı hataları için kullanıcıya anlaşılır mesajlar verilir, uygulama kapanmaz.
- Okuma ve dinleme aynı anda yapılamaz (mikrofon hoparlörden çıkan sesi de metne çevirmesin diye).

### Sınıf yapısı

| Sınıf | Görev |
|---|---|
| `SpeechSpeaker` | Metni sesli okur (okuma, duraklatma, devam, durdurma, ses ve hız seçimi) |
| `SpeechListener` | Mikrofonu dinler, konuşmayı metne çevirir, dil listesini ve hataları yönetir |
| `RecognitionItem` | Tanınan bir konuşma parçası: zaman, metin, güven oranı |
| `TranscriptStorage` | Tanınan metinleri `.txt` dosyasına kaydeder |
| `Form1` | Arayüz; sınıfların olaylarını dinler |

## Ekran Görüntüleri

**Metni sesli okuma (okuma aktifken):**
<img width="756" height="586" alt="Ekran görüntüsü 2026-11-29 074337" src="https://github.com/user-attachments/assets/ed69e8dd-7748-4d7e-a896-92faeafe47e7" />



**Mikrofondan konuşmayı metne çevirme (dinleme aktifken):**

<img width="762" height="611" alt="Ekran görüntüsü 2026-11-29 074450" src="https://github.com/user-attachments/assets/a20360f8-e602-4b6e-9435-0bed32333373" />


## Bilinen Sınırlamalar / Geliştirme Notları

- Yalnızca Windows'ta çalışır (`System.Speech`).
- Konuşma tanıma, Windows'ta yüklü tanıma dillerine bağlıdır. Geliştirme bilgisayarında İngilizce (ABD) tanıyıcı yüklüdür, Türkçe tanıyıcı yoktur. Türkçe sesli okuma ise Türkçe ses yüklüyse çalışır.
- Tanıma doğruluğu mikrofona ve ortam gürültüsüne bağlıdır.
- Okuma duraklatıldığında cümlenin ortasında durur ve kaldığı yerden devam eder.
- Olası geliştirmeler: Türkçe için bulut tabanlı veya çevrimdışı bir tanıma motoru, canlı (kısmi) metin gösterimi, ses dosyasından metne çevirme, okumayı ses dosyası olarak kaydetme.

## Öğrenci Bilgileri

- **Ad Soyad:** Zehra Özdemir
- **Öğrenci No:** 250541082
- **Ders:** Nesne Tabanlı Programlama (YMH219)
