# YMH219-SpeechApp — Speech-to-Text ve Text-to-Speech Uygulaması

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi (6. Ödev). Ses ve metin arasında **çift yönlü dönüşüm** yapan bir Windows Forms uygulaması:

- **Text-to-Speech (TTS):** RichTextBox'a yazılan metin seçilen sesle, ayarlanabilir hız ve ses düzeyiyle okunur; okunan kelime anlık olarak vurgulanır.
- **Speech-to-Text (STT):** Mikrofondan alınan konuşma (veya bir WAV dosyası) metne dönüştürülür ve **zaman damgası + güven oranı** ile listelenir.

## Kullanılan Teknolojiler

| Teknoloji | Açıklama |
|---|---|
| C# / .NET 10 (`net10.0-windows`) | Dil ve çalışma zamanı |
| Windows Forms | Arayüz (TableLayoutPanel, RichTextBox, TrackBar, ProgressBar, StatusStrip) |
| **System.Speech** (NuGet `System.Speech` 10.0.0) | `SpeechSynthesizer` (TTS) ve `SpeechRecognitionEngine` (STT) — Windows'un yerleşik konuşma motorları |
| `DictationGrammar` / `Choices` + `GrammarBuilder` | Serbest dikte, sabit ifade listesi veya ikisi birlikte (ifade listesi öncelikli) |

İnternet bağlantısı veya bulut servisi gerekmez; Windows'ta yüklü sesler ve konuşma tanıyıcı kullanılır.

## Mimari ve Sınıf Tasarımı

```
YMH219-SpeechApp/
├── src/SpeechApp.Core/               # Konuşma mantığı (arayüzden bağımsız, test edilebilir)
│   ├── MetinOkuyucu.cs               # SpeechSynthesizer sarmalayıcı: ses seçimi, hız, ses düzeyi,
│   │                                 #   Oku / Duraklat / DevamEt / Durdur, WAV'a kaydet, olaylar
│   ├── KonusmaTanimaServisi.cs       # SpeechRecognitionEngine sarmalayıcı: mikrofondan / WAV'dan tanıma,
│   │                                 #   yüklü diller, ses seviyesi, tahmin ve sonuç olayları
│   ├── MetinDosyasi.cs               # Tanınan metni UTF-8 .txt dosyasına kaydetme
│   └── SesDurumu.cs                  # OkumaDurumu, DinlemeDurumu, TanimaSonucu (record), SesIslemException
├── src/SpeechApp/                    # Windows Forms
│   └── Forms/AnaForm.cs (+Designer)  # İki bölmeli arayüz; Core sınıflarının olaylarını UI iş parçacığına aktarır
└── tests/SpeechApp.Tests/            # 11 otomatik test — gerçek TTS/STT motorlarıyla
```

- `MetinOkuyucu` ve `KonusmaTanimaServisi` `IDisposable`'dır; form kapanırken motorlar serbest bırakılır.
- Motor olayları arka plan iş parçacığında gelir; form `BeginInvoke` ile arayüzü güvenli şekilde günceller.
- Tüm donanım/servis hataları `SesIslemException` olarak anlaşılır Türkçe mesajla yukarı iletilir; form bunu mesaj kutusu ve durum çubuğunda gösterir, uygulama kapanmaz.

## Kurulum ve Çalıştırma

1. **Windows 10/11**, **.NET 10 SDK**, **Visual Studio 2022 (17.14+) / 2026** (".NET masaüstü geliştirme" iş yükü).
2. `git clone https://github.com/semaelmahmud/YMH219-SpeechApp.git` → `YMH219-SpeechApp.sln` dosyasını açın. İlk derlemede `System.Speech` NuGet paketi otomatik geri yüklenir.
3. Başlangıç projesi **SpeechApp** → **Ctrl+F5**.
4. Konuşma tanıma için Windows'ta bir tanıyıcı dili yüklü olmalıdır (*Ayarlar → Zaman ve dil → Konuşma*). Bu bilgisayarda yüklü olan: **en-US**. Türkçe tanıyıcı yüklü değilse Türkçe konuşma doğru tanınmaz.
5. Mikrofon için: *Ayarlar → Gizlilik ve güvenlik → Mikrofon* altında masaüstü uygulamalarının mikrofona erişimi açık olmalıdır.
6. Testler: `dotnet run --project tests/SpeechApp.Tests` (sonuçlar `test-results.txt` dosyasına yazılır).

## Temel Özellikler (Asgari Gereksinimler)

- ✅ **TTS:** RichTextBox içindeki metin sesli okunur (**Seslendir**).
- ✅ **Başlat, Duraklat / Devam Et, Durdur ve Temizle** işlevleri.
- ✅ **STT:** Mikrofondan alınan konuşma metin alanına aktarılır (**Dinlemeyi Başlat / Durdur**); konuşurken anlık tahmin ve mikrofon seviye göstergesi.
- ✅ **Anlaşılır hata mesajları:** mikrofon yok / kullanılamıyor, tanıyıcı dili yüklü değil, hoparlör yok, boş metin, WAV dosyası bulunamadı/okunamadı, dosya yazılamadı. Dinleme başladıktan 6 sn sonra mikrofondan hiç ses gelmiyorsa uyarı gösterilir.
- ✅ **Aktif işlem açıkça gösterilir:** renkli durum şeritleri — TTS: `HAZIR` (gri) / `KONUŞUYOR` (yeşil) / `DURAKLATILDI` (turuncu); STT: `DİNLEME KAPALI` (gri) / `DİNLİYOR` (kırmızı). Ayrıca okunan kelime sarı ile vurgulanır, duruma uymayan butonlar pasifleşir ve alt durum çubuğunda zaman damgalı bilgi verilir.

## İsteğe Bağlı Geliştirmeler

- ⭐ **Ses seçimi** (yüklü tüm sesler) ve **hız** (-10…+10) + **ses düzeyi** (0…100) ayarı
- ⭐ **Dönüştürülen metni .txt dosyasına kaydetme** (**TXT Kaydet**)
- ⭐ **Konuşma tanıma sonuçlarını zaman damgasıyla listeleme** (`[ss:dd:sn] metin (güven: %)`)
- ⭐ Okunan metni **WAV dosyasına kaydetme** ve **WAV dosyasından tanıma** (mikrofon olmadan STT denemesi)
- ⭐ Tanınan metni tek tıkla seslendirme bölümüne aktarma (**← Seslendirmeye Aktar**)
- ⭐ **Tanıma modu:** *Serbest dikte* / *Yalnızca ifade listesi* / *İfade listesi + serbest dikte (önerilen)* ve düzenlenebilir **İfade Listesi**; listedeki ifadeler yeşil gösterilir
- ⭐ **Sesimi Tanıt (Windows):** Windows konuşma eğitimini açar (serbest dikte doğruluğunu artırır)

## Mikrofon Testi ve Doğruluk

Gerçek mikrofon testinde (kullanıcı İngilizce konuştu) uygulama sesi aldı ve sonuçları zaman damgası ve güven oranıyla listeledi; cümlelerin bir bölümü doğru tanındı (ör. *"I would like to talk about the…"*, *"technology makes our lives easier because it…"*), ancak serbest dikte modunda birçok kelime hatalıydı ve güven %0–6 idi. Bu, System.Speech masaüstü tanıyıcısının eğitilmemiş profille serbest dikte yaparken beklenen bir davranıştır. Doğruluğu artırmak için:

1. **"İfade listesi + serbest dikte"** modunu kullanın (varsayılan). Sık kullanılan ifadeleri **İfade Listesi...** ile ekleyin; bunlar çok daha yüksek doğrulukla tanınır. Yalnızca komut gerekiyorsa **Yalnızca ifade listesi** modunu seçin.
2. **Sesimi Tanıt (Windows)** ile Windows konuşma eğitimini bir kez tamamlayın.
3. Mikrofona yakın, sessiz bir ortamda, net ve orta hızda konuşun; kulaklık mikrofonu dahili mikrofondan daha iyi sonuç verir.
4. Türkçe konuşma için Windows'a Türkçe konuşma tanıyıcı yüklü olmalıdır (bu bilgisayarda yalnızca en-US var).

## Ekran Görüntüleri

**Seslendirme duraklatıldı (okunan kelime vurgulu); sağda "İfade listesi + serbest dikte" moduyla bir WAV dosyasından tanınan metin — ifade listesinden gelen sonuçlar yeşil (%82, %89), dikte sonucu siyah (%74):**

![Seslendirme ve ifade tanıma](docs/screenshots/01-seslendirme-ve-ifade-tanima-guncel.png)

**Mikrofon dinleniyor — "DİNLİYOR" göstergesi, mikrofon seviye çubuğu ve konuşma sürerken anlık tahmin:**

![Mikrofon dinleme](docs/screenshots/02-mikrofon-dinleme-guncel.png)

## Test Sonuçları

Bkz. [TEST_REPORT.md](TEST_REPORT.md) — 13/13 otomatik test geçti (gerçek Windows TTS/STT motorlarıyla), ayrıca tüm arayüz işlevleri Windows üzerinde elle denendi.

## Bilinen Sınırlamalar

- Tanıma doğruluğu yüklü tanıyıcı diline bağlıdır. Bu bilgisayarda yalnızca **en-US** tanıyıcı ve **İngilizce** sesler yüklüdür; Türkçe metin İngilizce sesle okunur, Türkçe konuşma İngilizce olarak (yanlış) tanınır.
- Serbest dikte, özellikle eğitilmemiş profil, aksan, gürültü veya hızlı konuşmada düşük güvenle hatalı sonuç verebilir; System.Speech dikte güven değerleri doğru cümlelerde bile düşük görünür. Yüksek doğruluk gereken durumlarda ifade listesi modu kullanılmalıdır.
- System.Speech yalnızca Windows'ta çalışır.

## Öğrenci Bilgileri

- **Ad Soyad:** Sema Elmahmud
- **Öğrenci No:** 250541618
- **E-posta:** 250541618@firat.edu.tr
- **Ders:** Nesne Tabanlı Programlama (YMH 219)

## Yapay Zekâ Kullanımı

Bu projenin geliştirilmesinde yapay zekâ asistanı **Claude (Anthropic)** kullanılmıştır. Kodun büyük bölümü, README ve test raporu Claude yardımıyla hazırlanmıştır. Proje tarafımdan Windows üzerinde Visual Studio ile derlenmiş, çalıştırılmış ve test edilmiştir; test sonuçları ve ekran görüntüleri bu çalıştırmalardan alınmıştır.
