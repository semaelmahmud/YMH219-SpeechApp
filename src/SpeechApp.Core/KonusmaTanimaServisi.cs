using System.Globalization;
using System.Speech.Recognition;

namespace SpeechApp.Core;

/// <summary>
/// SpeechRecognitionEngine sarmalayıcısı: mikrofondan (veya WAV dosyasından) konuşmayı metne çevirir.
/// Üç mod: serbest dikte (DictationGrammar), yalnızca ifade listesi (Choices) veya ikisi birlikte
/// (ifade listesi daha yüksek öncelik ve ağırlıkla). Sabit ifadeler serbest dikteye göre çok daha doğru tanınır.
/// </summary>
public sealed class KonusmaTanimaServisi : IDisposable
{
    private SpeechRecognitionEngine? _motor;

    public DinlemeDurumu Durum { get; private set; } = DinlemeDurumu.Kapali;

    /// <summary>Dilbilgisi modu (bir sonraki Başlat çağrısında uygulanır).</summary>
    public TanimaModu Mod { get; set; } = TanimaModu.SerbestDikte;

    /// <summary>Cümle sonu kabul edilen sessizlik süresi. Kısa tutmak cümlelerin bölünmesine, uzun tutmak gecikmeye yol açar.</summary>
    public TimeSpan CumleSonuSessizligi { get; set; } = TimeSpan.FromMilliseconds(700);

    /// <summary>Varsayılan ifade listesi (İngilizce tanıyıcı için örnek komutlar).</summary>
    public static readonly IReadOnlyList<string> VarsayilanIfadeler = new[]
    {
        "hello", "good morning", "good evening", "thank you", "how are you", "yes", "no",
        "open the window", "close the window", "start listening", "stop listening",
        "read the text", "clear the text", "what time is it", "my name is", "see you later"
    };
    public string? AktifDil { get; private set; }

    /// <summary>Kesinleşmiş tanıma sonucu.</summary>
    public event EventHandler<TanimaSonucu>? Tanindi;
    /// <summary>Konuşma sürerken geçici tahmin (canlı gösterim).</summary>
    public event EventHandler<string>? Tahmin;
    /// <summary>Konuşma algılandı ama anlaşılamadı.</summary>
    public event EventHandler? Anlasilamadi;
    /// <summary>Mikrofon ses düzeyi 0-100 (mikrofon testi için).</summary>
    public event EventHandler<int>? SesSeviyesi;
    public event EventHandler<DinlemeDurumu>? DurumDegisti;
    /// <summary>Dosyadan tanıma bittiğinde (giriş akışı sona erdi).</summary>
    public event EventHandler? GirisBitti;

    /// <summary>Bilgisayarda yüklü konuşma tanıyıcılarının dilleri (ör. en-US).</summary>
    public static IReadOnlyList<CultureInfo> YukluDiller()
    {
        try { return SpeechRecognitionEngine.InstalledRecognizers().Select(r => r.Culture).ToList(); }
        catch (Exception) { return Array.Empty<CultureInfo>(); }
    }

    /// <summary>Varsayılan mikrofondan sürekli dinlemeyi başlatır.</summary>
    public void MikrofondanBaslat(CultureInfo dil, IEnumerable<string>? ifadeler = null)
    {
        var motor = MotorOlustur(dil, ifadeler);
        try { motor.SetInputToDefaultAudioDevice(); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            motor.Dispose();
            throw new SesIslemException("Mikrofon bulunamadı veya kullanılamıyor. Bir mikrofon bağlayın ve Windows " +
                                        "Ayarlar > Gizlilik > Mikrofon bölümünden masaüstü uygulamalarına izin verin.", ex);
        }
        Calistir(motor);
    }

    /// <summary>Bir WAV dosyasındaki konuşmayı tanır (mikrofon olmadan test için).</summary>
    public void DosyadanBaslat(string wavYolu, CultureInfo dil, IEnumerable<string>? ifadeler = null)
    {
        if (!File.Exists(wavYolu)) throw new SesIslemException("WAV dosyası bulunamadı: " + wavYolu);
        var motor = MotorOlustur(dil, ifadeler);
        try { motor.SetInputToWaveFile(wavYolu); }
        catch (Exception ex)
        {
            motor.Dispose();
            throw new SesIslemException("WAV dosyası okunamadı: " + ex.Message, ex);
        }
        Calistir(motor);
    }

    private SpeechRecognitionEngine MotorOlustur(CultureInfo dil, IEnumerable<string>? ifadeler)
    {
        Durdur();
        SpeechRecognitionEngine motor;
        try { motor = new SpeechRecognitionEngine(dil); }
        catch (ArgumentException ex)
        {
            throw new SesIslemException($"'{dil.Name}' dili için konuşma tanıyıcı yüklü değil. Yüklü diller: " +
                string.Join(", ", YukluDiller().Select(c => c.Name)), ex);
        }

        var liste = ifadeler?.Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
                    ?? Array.Empty<string>();
        var mod = Mod;
        if (mod != TanimaModu.SerbestDikte && liste.Length == 0)
        {
            motor.Dispose();
            throw new SesIslemException("Seçilen mod için ifade listesi boş. En az bir ifade girin veya 'Serbest dikte' modunu seçin.");
        }
        try
        {
            if (mod != TanimaModu.SerbestDikte)
                // İfade listesi: yüksek öncelik + ağırlık; tanıyıcı eşleşme bulduğunda bunu dikteye tercih eder.
                motor.LoadGrammar(new Grammar(new GrammarBuilder(new Choices(liste)) { Culture = dil })
                    { Name = "ifadeler", Priority = 127, Weight = 1.0f });
            if (mod != TanimaModu.IfadeListesi)
                motor.LoadGrammar(new DictationGrammar { Name = "dikte", Priority = 0, Weight = mod == TanimaModu.IfadeVeDikte ? 0.5f : 1.0f });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
        {
            motor.Dispose();
            throw new SesIslemException("Dilbilgisi yüklenemedi: " + ex.Message, ex);
        }

        // Sessizlik süreleri: cümlenin bitti sayılması için beklenen süre (varsayılan ~150 ms cümleleri parçalayabilir).
        motor.EndSilenceTimeout = CumleSonuSessizligi;
        motor.EndSilenceTimeoutAmbiguous = CumleSonuSessizligi + TimeSpan.FromMilliseconds(300);
        motor.InitialSilenceTimeout = TimeSpan.Zero;   // sessizlikte dinlemeyi kesme
        motor.BabbleTimeout = TimeSpan.Zero;

        motor.SpeechRecognized += (_, e) =>
            Tanindi?.Invoke(this, new TanimaSonucu(e.Result.Text, e.Result.Confidence, DateTime.Now, e.Result.Grammar?.Name ?? "dikte"));
        motor.SpeechHypothesized += (_, e) => Tahmin?.Invoke(this, e.Result.Text);
        motor.SpeechRecognitionRejected += (_, _) => Anlasilamadi?.Invoke(this, EventArgs.Empty);
        motor.AudioLevelUpdated += (_, e) => SesSeviyesi?.Invoke(this, e.AudioLevel);
        motor.RecognizeCompleted += (_, e) =>
        {
            // Dosya girişi bittiğinde (InputStreamEnded) veya hata/iptal durumunda
            if (e.InputStreamEnded) GirisBitti?.Invoke(this, EventArgs.Empty);
            if (ReferenceEquals(motor, _motor)) DurumAyarla(DinlemeDurumu.Kapali);
        };
        AktifDil = dil.Name;
        return motor;
    }

    private void Calistir(SpeechRecognitionEngine motor)
    {
        _motor = motor;
        try { motor.RecognizeAsync(RecognizeMode.Multiple); }
        catch (InvalidOperationException ex)
        {
            _motor = null;
            motor.Dispose();
            throw new SesIslemException("Konuşma tanıma başlatılamadı: " + ex.Message, ex);
        }
        DurumAyarla(DinlemeDurumu.Dinliyor);
    }

    public void Durdur()
    {
        var m = _motor;
        _motor = null;
        if (m is null) return;
        try { m.RecognizeAsyncCancel(); } catch { }
        m.Dispose();
        DurumAyarla(DinlemeDurumu.Kapali);
    }

    private void DurumAyarla(DinlemeDurumu d)
    {
        if (Durum == d) return;
        Durum = d;
        DurumDegisti?.Invoke(this, d);
    }

    public void Dispose() => Durdur();
}
