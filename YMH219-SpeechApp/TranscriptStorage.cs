using System.Text;

namespace YMH219_SpeechApp;

/// <summary>Tanınan konuşma metinlerini .txt dosyasına kaydeder.</summary>
public static class TranscriptStorage
{
    /// <summary>Kayıtları dosyaya yazar. Olmazsa false döner ve sebebi errorMessage'a yazar.</summary>
    public static bool TrySave(string filePath, IEnumerable<RecognitionItem> items, out string errorMessage)
    {
        errorMessage = string.Empty;

        try
        {
            File.WriteAllLines(filePath, items.Select(i => i.ToString()), new UTF8Encoding(true));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            errorMessage = "Dosya kaydedilemedi: " + ex.Message;
            return false;
        }
    }
}