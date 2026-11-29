using System.Collections.Concurrent;
using System.Globalization;
using SpeechApp.Core;

namespace SpeechApp.Tests;

public static class SesTests
{
    private static string GeciciWav() => Path.Combine(Path.GetTempPath(), "ymh219-speech-" + Guid.NewGuid() + ".wav");

    /// <summary>İngilizce bir ses seçer (tanıyıcı genelde en-US olduğundan gidiş-dönüş testleri için).</summary>
    private static MetinOkuyucu IngilizceOkuyucu(out string ses)
    {
        var o = new MetinOkuyucu();
        var en = o.SesBilgileri.FirstOrDefault(v => v.Dil.StartsWith("en", StringComparison.OrdinalIgnoreCase));
        if (en.Ad is null) throw new Exception("İngilizce TTS sesi yüklü değil: " + string.Join(", ", o.SesBilgileri.Select(v => v.Ad)));
        o.SesSec(en.Ad);
        ses = en.Ad;
        return o;
    }

    private static CultureInfo IngilizceTaniyici()
    {
        var dil = KonusmaTanimaServisi.YukluDiller().FirstOrDefault(c => c.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase));
        return dil ?? throw new Exception("İngilizce konuşma tanıyıcı yüklü değil: " + string.Join(", ", KonusmaTanimaServisi.YukluDiller()));
    }

    [Test]
    public static void YukluSeslerVeTaniyicilarListelenir()
    {
        using var o = new MetinOkuyucu();
        Assert.True(o.Sesler.Count > 0, "En az bir TTS sesi olmalı");
        TestRunner.Bilgi("Yüklü TTS sesleri: " + string.Join("; ", o.SesBilgileri.Select(v => $"{v.Ad} [{v.Dil}]")));
        var diller = KonusmaTanimaServisi.YukluDiller();
        Assert.True(diller.Count > 0, "En az bir konuşma tanıyıcı olmalı");
        TestRunner.Bilgi("Yüklü konuşma tanıyıcı dilleri: " + string.Join(", ", diller.Select(d => d.Name)));
    }

    [Test]
    public static void WavKaydet_GecerliSesDosyasiUretir()
    {
        using var o = IngilizceOkuyucu(out _);
        var yol = GeciciWav();
        o.WavOlarakKaydet("This is a short test of the speech synthesizer.", yol);
        var bayt = File.ReadAllBytes(yol);
        Assert.True(bayt.Length > 20_000, $"WAV çok küçük: {bayt.Length} bayt");
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bayt, 0, 4));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(bayt, 8, 4));
    }

    [Test]
    public static void BosMetin_AnlasilirHataVerir()
    {
        using var o = new MetinOkuyucu();
        Assert.Throws<SesIslemException>(() => o.Oku("   "));
        Assert.Throws<SesIslemException>(() => o.WavOlarakKaydet("", GeciciWav()));
        Assert.Equal(OkumaDurumu.Hazir, o.Durum);
    }

    [Test]
    public static void Oku_Duraklat_DevamEt_Durdur_DurumGecisleri()
    {
        using var o = IngilizceOkuyucu(out _);
        o.SesDuzeyi = 15;  // test sırasında hoparlörden kısık sesle çalar
        var durumlar = new ConcurrentQueue<OkumaDurumu>();
        bool? iptalEdildi = null;
        using var bitti = new ManualResetEventSlim();
        o.DurumDegisti += (_, d) => durumlar.Enqueue(d);
        o.OkumaBitti += (_, iptal) => { iptalEdildi = iptal; bitti.Set(); };

        o.Oku("This sentence is long enough so that we can pause, resume and finally stop it before the end. One two three four five six seven eight nine ten.");
        Assert.Equal(OkumaDurumu.Konusuyor, o.Durum);
        Thread.Sleep(700);
        o.Duraklat();
        Assert.Equal(OkumaDurumu.Duraklatildi, o.Durum);
        Thread.Sleep(400);
        o.DevamEt();
        Assert.Equal(OkumaDurumu.Konusuyor, o.Durum);
        Thread.Sleep(400);
        o.Durdur();
        Assert.True(bitti.Wait(5000), "OkumaBitti olayı gelmeli");
        Assert.Equal(true, iptalEdildi, "Durdur ile bitince iptal = true olmalı");
        Assert.Equal(OkumaDurumu.Hazir, o.Durum);
        Assert.True(durumlar.SequenceEqual(new[] { OkumaDurumu.Konusuyor, OkumaDurumu.Duraklatildi, OkumaDurumu.Konusuyor, OkumaDurumu.Hazir }),
            "Durum sırası: " + string.Join(",", durumlar));
    }

    [Test]
    public static void Oku_SonunaKadarTamamlanir_KelimeIlerlemesiGelir()
    {
        using var o = IngilizceOkuyucu(out _);
        o.SesDuzeyi = 15;
        o.Hiz = 4;
        int kelime = 0;
        bool? iptal = null;
        using var bitti = new ManualResetEventSlim();
        o.KelimeOkunuyor += (_, _) => Interlocked.Increment(ref kelime);
        o.OkumaBitti += (_, i) => { iptal = i; bitti.Set(); };
        o.Oku("Hello world from the test.");
        Assert.True(bitti.Wait(10000), "Okuma 10 sn içinde bitmeli");
        Assert.Equal(false, iptal);
        Assert.True(kelime >= 4, $"Kelime ilerleme olayları gelmeli (gelen: {kelime})");
    }

    /// <summary>Gerçek gidiş-dönüş: TTS ile WAV üret → STT ile aynı WAV'ı tanı (belirli ifadeler dilbilgisi).</summary>
    [Test]
    public static void GidisDonus_TtsWav_SttIfadeTanir()
    {
        using var o = IngilizceOkuyucu(out var ses);
        var yol = GeciciWav();
        o.WavOlarakKaydet("open the window", yol);

        using var t = new KonusmaTanimaServisi();
        var sonuclar = new ConcurrentQueue<TanimaSonucu>();
        using var bitti = new ManualResetEventSlim();
        t.Tanindi += (_, s) => sonuclar.Enqueue(s);
        t.GirisBitti += (_, _) => bitti.Set();
        var dil = IngilizceTaniyici();
        t.Mod = TanimaModu.IfadeListesi;
        t.DosyadanBaslat(yol, dil, new[] { "open the window", "close the door", "play some music" });
        Assert.True(bitti.Wait(15000), "Dosya tanıma 15 sn içinde bitmeli");
        Assert.True(sonuclar.Any(s => s.Metin == "open the window"),
            "Tanınan: " + string.Join(" | ", sonuclar.Select(s => s.Metin)));
        TestRunner.Bilgi($"İfade gidiş-dönüş: ses='{ses}', tanıyıcı={dil.Name}, sonuç='{sonuclar.First().Metin}' güven=%{sonuclar.First().Guven * 100:0}");
    }

    /// <summary>Serbest dikte ile gidiş-dönüş (dilbilgisi kısıtı yok).</summary>
    [Test]
    public static void GidisDonus_TtsWav_SttDikte()
    {
        using var o = IngilizceOkuyucu(out _);
        var yol = GeciciWav();
        o.Hiz = -1;
        o.WavOlarakKaydet("Hello world. Today is a good day.", yol);

        using var t = new KonusmaTanimaServisi();
        var sonuclar = new ConcurrentQueue<TanimaSonucu>();
        using var bitti = new ManualResetEventSlim();
        t.Tanindi += (_, s) => sonuclar.Enqueue(s);
        t.GirisBitti += (_, _) => bitti.Set();
        t.DosyadanBaslat(yol, IngilizceTaniyici());
        Assert.True(bitti.Wait(20000), "Dikte tanıma 20 sn içinde bitmeli");
        var tum = string.Join(" ", sonuclar.Select(s => s.Metin)).ToLowerInvariant();
        TestRunner.Bilgi("Dikte gidiş-dönüş sonucu: \"" + tum + "\"");
        Assert.True(tum.Contains("hello") || tum.Contains("world") || tum.Contains("good day"), "Dikte sonucu beklenen kelimeleri içermeli: " + tum);
    }

    [Test]
    public static void OlmayanWav_AnlasilirHataVerir()
    {
        using var t = new KonusmaTanimaServisi();
        var ex = Assert.Throws<SesIslemException>(() => t.DosyadanBaslat(@"C:\olmayan\dosya.wav", CultureInfo.GetCultureInfo("en-US")));
        Assert.True(ex.Message.Contains("bulunamadı"), ex.Message);
        Assert.Equal(DinlemeDurumu.Kapali, t.Durum);
    }

    [Test]
    public static void YukluOlmayanDil_AnlasilirHataVerir()
    {
        using var t = new KonusmaTanimaServisi();
        var yol = GeciciWav();
        using (var o = IngilizceOkuyucu(out _)) o.WavOlarakKaydet("test", yol);
        var ex = Assert.Throws<SesIslemException>(() => t.DosyadanBaslat(yol, CultureInfo.GetCultureInfo("ja-JP")));
        Assert.True(ex.Message.Contains("yüklü değil"), ex.Message);
    }

    /// <summary>Mikrofon: varsa dinleme başlar ve durdurulur; yoksa uygulama çökmeden anlaşılır hata verir.</summary>
    [Test]
    public static void Mikrofon_BaslatDurdur_VeyaAnlasilirHata()
    {
        using var t = new KonusmaTanimaServisi();
        int seviyeOlayi = 0, enYuksek = 0;
        t.SesSeviyesi += (_, s) => { Interlocked.Increment(ref seviyeOlayi); enYuksek = Math.Max(enYuksek, s); };
        try
        {
            t.MikrofondanBaslat(IngilizceTaniyici());
            Assert.Equal(DinlemeDurumu.Dinliyor, t.Durum);
            Thread.Sleep(1500);
            t.Durdur();
            Assert.Equal(DinlemeDurumu.Kapali, t.Durum);
            TestRunner.Bilgi($"Mikrofon: dinleme başladı ve durdu; 1,5 sn'de {seviyeOlayi} ses seviyesi olayı, en yüksek seviye {enYuksek}.");
        }
        catch (SesIslemException ex)
        {
            Assert.Equal(DinlemeDurumu.Kapali, t.Durum);
            TestRunner.Bilgi("Mikrofon kullanılamadı (beklenen hata mesajı alındı): " + ex.Message);
        }
    }

    [Test]
    public static void TaninanMetin_TxtDosyasinaKaydedilir_BosMetinReddedilir()
    {
        var yol = Path.Combine(Path.GetTempPath(), "ymh219-speech-" + Guid.NewGuid() + ".txt");
        MetinDosyasi.Kaydet(yol, "[16:12:14] Hello  (güven: %82)\nçğıöşü");
        var icerik = File.ReadAllText(yol);
        Assert.True(icerik.Contains("Hello") && icerik.Contains("çğıöşü"), icerik);
        File.Delete(yol);
        Assert.Throws<SesIslemException>(() => MetinDosyasi.Kaydet(yol, "   "));
        Assert.Throws<SesIslemException>(() => MetinDosyasi.Kaydet(Path.Combine(Path.GetTempPath(), "yok-" + Guid.NewGuid(), "a.txt"), "x"));
    }

    /// <summary>Tek bir WAV dosyasını verilen modda tanır ve sonuçları döndürür.</summary>
    private static List<TanimaSonucu> WavTani(string yol, TanimaModu mod, IEnumerable<string>? ifadeler = null)
    {
        using var t = new KonusmaTanimaServisi { Mod = mod };
        var sonuclar = new ConcurrentQueue<TanimaSonucu>();
        using var bitti = new ManualResetEventSlim();
        t.Tanindi += (_, s) => sonuclar.Enqueue(s);
        t.GirisBitti += (_, _) => bitti.Set();
        t.DosyadanBaslat(yol, IngilizceTaniyici(), ifadeler);
        Assert.True(bitti.Wait(20000), "Tanıma 20 sn içinde bitmeli");
        return sonuclar.ToList();
    }

    /// <summary>
    /// Doğruluk iyileştirmesi: "İfade + dikte" modunda listedeki ifade, ifade dilbilgisinden (yüksek güvenle)
    /// tanınır; listede olmayan cümle ise dikteyle yine yazıya dökülür.
    /// </summary>
    [Test]
    public static void IfadeVeDikteModu_ListedekiIfadeOncelikli_DigerCumleDikteyle()
    {
        using var o = IngilizceOkuyucu(out _);
        var ifadeYolu = GeciciWav();
        var cumleYolu = GeciciWav();
        o.WavOlarakKaydet("what time is it", ifadeYolu);
        o.Hiz = -1;
        o.WavOlarakKaydet("Hello world. Today is a good day.", cumleYolu);

        var dikte = WavTani(ifadeYolu, TanimaModu.SerbestDikte);
        var karma = WavTani(ifadeYolu, TanimaModu.IfadeVeDikte, KonusmaTanimaServisi.VarsayilanIfadeler);
        var ifade = karma.FirstOrDefault(s => s.IfadeListesinden);
        Assert.True(ifade != null && ifade.Metin == "what time is it",
            "İfade listesinden tanınmalı: " + string.Join(" | ", karma.Select(s => s.ToString())));
        TestRunner.Bilgi($"\"what time is it\": serbest dikte → {string.Join(" | ", dikte.Select(s => $"'{s.Metin}' %{s.Guven * 100:0}"))}; " +
                         $"ifade+dikte → '{ifade!.Metin}' %{ifade.Guven * 100:0} (ifade listesi)");

        var cumle = WavTani(cumleYolu, TanimaModu.IfadeVeDikte, KonusmaTanimaServisi.VarsayilanIfadeler);
        var metin = string.Join(" ", cumle.Select(s => s.Metin)).ToLowerInvariant();
        TestRunner.Bilgi("İfade+dikte modunda listede olmayan cümle: \"" + metin + "\"");
        Assert.True(metin.Contains("world") || metin.Contains("good day"), "Liste dışı cümle dikteyle tanınmalı: " + metin);
    }

    [Test]
    public static void IfadeModu_BosListe_AnlasilirHata()
    {
        using var o = IngilizceOkuyucu(out _);
        var yol = GeciciWav();
        o.WavOlarakKaydet("hello", yol);
        using var t = new KonusmaTanimaServisi { Mod = TanimaModu.IfadeListesi };
        var ex = Assert.Throws<SesIslemException>(() => t.DosyadanBaslat(yol, IngilizceTaniyici(), new[] { " ", "" }));
        Assert.True(ex.Message.Contains("ifade listesi boş"), ex.Message);
        Assert.Equal(DinlemeDurumu.Kapali, t.Durum);
    }
}
