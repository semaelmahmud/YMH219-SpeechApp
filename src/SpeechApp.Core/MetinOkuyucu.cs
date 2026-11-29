using System.Speech.Synthesis;

namespace SpeechApp.Core;

/// <summary>
/// SpeechSynthesizer sarmalayıcısı: metni sesli okur (Text-to-Speech),
/// duraklatma / devam / durdurma ve ses-hız-ses tonu ayarlarını yönetir.
/// </summary>
public sealed class MetinOkuyucu : IDisposable
{
    private readonly SpeechSynthesizer _sentezleyici = new();
    private Prompt? _aktif;

    public OkumaDurumu Durum { get; private set; } = OkumaDurumu.Hazir;

    /// <summary>Durum değiştiğinde (konuşmaya başladı / duraklatıldı / bitti).</summary>
    public event EventHandler<OkumaDurumu>? DurumDegisti;
    /// <summary>Okunan kelimenin metindeki konumu (vurgulama için).</summary>
    public event EventHandler<(int Konum, int Uzunluk, string Kelime)>? KelimeOkunuyor;
    /// <summary>Okuma tamamlandı veya iptal edildi (true = iptal).</summary>
    public event EventHandler<bool>? OkumaBitti;

    public MetinOkuyucu()
    {
        _sentezleyici.SpeakProgress += (_, e) =>
        {
            // Yalnızca hoparlörden okuma sırasında bildir; WAV kaydı (senkron Speak) kelime vurgusu üretmesin.
            if (_aktif is not null) KelimeOkunuyor?.Invoke(this, (e.CharacterPosition, e.CharacterCount, e.Text));
        };
        _sentezleyici.SpeakCompleted += (_, e) =>
        {
            if (!ReferenceEquals(e.Prompt, _aktif)) return;
            _aktif = null;
            DurumAyarla(OkumaDurumu.Hazir);
            OkumaBitti?.Invoke(this, e.Cancelled);
        };
    }

    /// <summary>Yüklü sesler (ör. Microsoft Zira Desktop - English (United States)).</summary>
    public IReadOnlyList<string> Sesler =>
        _sentezleyici.GetInstalledVoices().Where(v => v.Enabled).Select(v => v.VoiceInfo.Name).ToList();

    /// <summary>Yüklü seslerin adı ve dili (ör. en-US, tr-TR).</summary>
    public IReadOnlyList<(string Ad, string Dil)> SesBilgileri =>
        _sentezleyici.GetInstalledVoices().Where(v => v.Enabled)
            .Select(v => (v.VoiceInfo.Name, v.VoiceInfo.Culture.Name)).ToList();

    public string SeciliSes => _sentezleyici.Voice.Name;

    public void SesSec(string ad)
    {
        try { _sentezleyici.SelectVoice(ad); }
        catch (ArgumentException ex) { throw new SesIslemException($"'{ad}' sesi kullanılamıyor.", ex); }
    }

    /// <summary>Okuma hızı: -10 (en yavaş) … +10 (en hızlı).</summary>
    public int Hiz { get => _sentezleyici.Rate; set => _sentezleyici.Rate = Math.Clamp(value, -10, 10); }

    /// <summary>Ses düzeyi: 0 … 100.</summary>
    public int SesDuzeyi { get => _sentezleyici.Volume; set => _sentezleyici.Volume = Math.Clamp(value, 0, 100); }

    /// <summary>Metni varsayılan ses cihazından okumaya başlar (asenkron; arayüz donmaz).</summary>
    public void Oku(string metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) throw new SesIslemException("Okunacak metin boş.");
        Durdur();
        try { _sentezleyici.SetOutputToDefaultAudioDevice(); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            throw new SesIslemException("Ses çıkış cihazı (hoparlör/kulaklık) bulunamadı veya kullanılamıyor.", ex);
        }
        _aktif = _sentezleyici.SpeakAsync(metin);
        DurumAyarla(OkumaDurumu.Konusuyor);
    }

    public void Duraklat()
    {
        if (Durum != OkumaDurumu.Konusuyor) return;
        _sentezleyici.Pause();
        DurumAyarla(OkumaDurumu.Duraklatildi);
    }

    public void DevamEt()
    {
        if (Durum != OkumaDurumu.Duraklatildi) return;
        _sentezleyici.Resume();
        DurumAyarla(OkumaDurumu.Konusuyor);
    }

    /// <summary>Okumayı tamamen durdurur (duraklatılmış olsa bile).</summary>
    public void Durdur()
    {
        if (Durum == OkumaDurumu.Hazir && _aktif is null) return;
        if (Durum == OkumaDurumu.Duraklatildi) _sentezleyici.Resume(); // duraklatılmış konuşma iptal edilebilsin
        _sentezleyici.SpeakAsyncCancelAll();
    }

    /// <summary>Metni bir WAV dosyasına kaydeder (senkron). İsteğe bağlı geliştirme + testler için.</summary>
    public void WavOlarakKaydet(string metin, string dosyaYolu)
    {
        if (string.IsNullOrWhiteSpace(metin)) throw new SesIslemException("Kaydedilecek metin boş.");
        try
        {
            _sentezleyici.SetOutputToWaveFile(dosyaYolu);
            _sentezleyici.Speak(metin);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new SesIslemException("WAV dosyası yazılamadı: " + ex.Message, ex);
        }
        finally
        {
            _sentezleyici.SetOutputToNull();
        }
    }

    private void DurumAyarla(OkumaDurumu yeni)
    {
        if (Durum == yeni) return;
        Durum = yeni;
        DurumDegisti?.Invoke(this, yeni);
    }

    public void Dispose()
    {
        try { _sentezleyici.SpeakAsyncCancelAll(); } catch { }
        _sentezleyici.Dispose();
    }
}
