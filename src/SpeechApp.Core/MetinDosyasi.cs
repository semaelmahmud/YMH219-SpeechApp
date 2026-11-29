using System.Text;

namespace SpeechApp.Core;

/// <summary>Tanınan (dönüştürülen) metni UTF-8 .txt dosyasına kaydeder.</summary>
public static class MetinDosyasi
{
    public static void Kaydet(string dosyaYolu, string metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) throw new SesIslemException("Kaydedilecek tanınmış metin yok.");
        try
        {
            var baslik = $"# YMH219-SpeechApp — Tanınan metin ({DateTime.Now:dd.MM.yyyy HH:mm:ss}){Environment.NewLine}";
            File.WriteAllText(dosyaYolu, baslik + metin.TrimEnd() + Environment.NewLine, new UTF8Encoding(true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new SesIslemException("Metin dosyası yazılamadı: " + ex.Message, ex);
        }
    }
}
