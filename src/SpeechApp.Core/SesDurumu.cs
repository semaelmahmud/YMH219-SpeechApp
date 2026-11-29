namespace SpeechApp.Core;

/// <summary>Metin okuma (TTS) durumu.</summary>
public enum OkumaDurumu { Hazir, Konusuyor, Duraklatildi }

/// <summary>Konuşma tanıma (STT) durumu.</summary>
public enum DinlemeDurumu { Kapali, Dinliyor }

/// <summary>Konuşma tanıma dilbilgisi modu.</summary>
public enum TanimaModu
{
    /// <summary>Serbest dikte: her şeyi yazmaya çalışır, doğruluğu en düşük moddur.</summary>
    SerbestDikte,
    /// <summary>Yalnızca verilen ifade listesi: doğruluk en yüksek, liste dışı konuşma reddedilir.</summary>
    IfadeListesi,
    /// <summary>İfade listesi öncelikli + serbest dikte: listedeki ifadeler yüksek doğrulukla, gerisi dikteyle.</summary>
    IfadeVeDikte
}

/// <summary>Bir tanıma sonucu: metin, güven oranı, zaman ve hangi dilbilgisinden geldiği.</summary>
public sealed record TanimaSonucu(string Metin, float Guven, DateTime Zaman, string Kaynak = "dikte")
{
    public bool IfadeListesinden => Kaynak == "ifadeler";
    public override string ToString() =>
        $"[{Zaman:HH:mm:ss}] {Metin}  (güven: %{Guven * 100:0}{(IfadeListesinden ? ", ifade listesi" : "")})";
}

/// <summary>Ses işlemlerinde kullanıcıya gösterilecek anlaşılır hata.</summary>
public class SesIslemException : Exception
{
    public SesIslemException(string message, Exception? inner = null) : base(message, inner) { }
}
