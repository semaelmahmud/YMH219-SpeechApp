# YMH219-SpeechApp — Test Raporu

**Ortam:** Windows 11 (NT 10.0.26300), Visual Studio 2026 Insiders, .NET SDK 11.0.100-rc.3, çalışma zamanı .NET 10.0.14
**Tarih:** 28–29.11.2026 (son çalıştırma 29.11.2026 14:13)
**Yüklü TTS sesleri:** Microsoft David Desktop, Microsoft Zira Desktop, Microsoft David, Microsoft Mark, Microsoft Zira (hepsi en-US)
**Yüklü konuşma tanıyıcı:** en-US

## 1. Derleme

✅ Visual Studio → Çözümü Yeniden Derle (29.11.2026 14:12): **3 başarılı, 0 başarısız**; Hata Listesi: **0 hata, 0 uyarı**. `System.Speech` 10.0.0 NuGet paketi ilk derlemede sorunsuz geri yüklendi.

## 2. Otomatik Testler — 13/13 GEÇTİ (gerçek TTS/STT motorları)

```
[GEÇTİ]  SesTests.YukluSeslerVeTaniyicilarListelenir
[GEÇTİ]  SesTests.WavKaydet_GecerliSesDosyasiUretir
[GEÇTİ]  SesTests.BosMetin_AnlasilirHataVerir
[GEÇTİ]  SesTests.Oku_Duraklat_DevamEt_Durdur_DurumGecisleri
[GEÇTİ]  SesTests.Oku_SonunaKadarTamamlanir_KelimeIlerlemesiGelir
[GEÇTİ]  SesTests.GidisDonus_TtsWav_SttIfadeTanir
[GEÇTİ]  SesTests.GidisDonus_TtsWav_SttDikte
[GEÇTİ]  SesTests.OlmayanWav_AnlasilirHataVerir
[GEÇTİ]  SesTests.YukluOlmayanDil_AnlasilirHataVerir
[GEÇTİ]  SesTests.Mikrofon_BaslatDurdur_VeyaAnlasilirHata
[GEÇTİ]  SesTests.TaninanMetin_TxtDosyasinaKaydedilir_BosMetinReddedilir
[GEÇTİ]  SesTests.IfadeVeDikteModu_ListedekiIfadeOncelikli_DigerCumleDikteyle
[GEÇTİ]  SesTests.IfadeModu_BosListe_AnlasilirHata
Toplam: 13, Geçen: 13, Kalan: 0
```

Testlerin kaydettiği notlar:
- **Gidiş-dönüş (ifade):** TTS ile "open the window" WAV'a yazıldı → STT `Choices` dilbilgisiyle tanıdı: `open the window`, güven %95.
- **Gidiş-dönüş (dikte):** TTS → WAV → serbest dikte: `"hello world today is a good day"` (birebir).
- **Mikrofon (otomatik test):** dinleme motoru başladı ve durdu; test sırasında kimse konuşmadığı için seviye 0 (gerçek konuşma testi için bkz. Bölüm 3, #14).
- **Doğruluk karşılaştırması ("what time is it", aynı TTS kaydı):** serbest dikte → `What time is it` **%63**; ifade listesi + dikte → `what time is it` **%87** (ifade listesinden).
- **İfade + dikte modunda liste dışı cümle:** `"hello world today is a good day"` — dikteyle yine doğru yazıldı.

## 3. Arayüz Testleri (Windows, uygulama elle kullanılarak)

| # | Senaryo | Sonuç |
|---|---|---|
| 1 | Uygulama açılışı: yüklü sesler ve tanıyıcı dili listelendi, durum şeritleri `HAZIR` / `DİNLEME KAPALI` | ✅ |
| 2 | **Seslendir** → hoparlörden okuma başladı, şerit yeşil `KONUŞUYOR`, okunan kelime sarı vurgulandı | ✅ |
| 3 | **Duraklat** → şerit turuncu `DURAKLATILDI`, buton "Devam Et" oldu; **Devam Et** → okuma kaldığı yerden sürdü | ✅ |
| 4 | **Durdur** → okuma kesildi, şerit `HAZIR`, durum çubuğu "Okuma durduruldu." | ✅ |
| 5 | Ses **Zira Desktop** seçildi, hız +5, ses düzeyi 95 → etiketler güncellendi; WAV süresi 9,22 sn → 4,96 sn'ye düştü (hız ayarı etkili) | ✅ |
| 6 | **WAV Kaydet** → `speech_tts_ornek.wav` (22050 Hz, 16 bit, mono, 9,22 sn) oluştu | ✅ |
| 7 | **WAV Dosyasından Tanı** → `[ss:dd:sn] Hello (güven: %82)`, `this is a wire leech to 19 speech application (%67)`… — İngilizce bölüm büyük ölçüde doğru, Türkçe cümle (en-US tanıyıcı) yanlış tanındı (beklenen) | ✅ |
| 8 | **← Seslendirmeye Aktar** → son tanınan metin TTS kutusuna kopyalandı | ✅ |
| 9 | **TXT Kaydet** (liste boşken) → "Kaydedilecek tanınmış metin yok." hata mesajı, uygulama çalışmaya devam etti | ✅ |
| 10 | **TXT Kaydet** → `speech_taninan.txt` UTF-8, başlık + zaman damgalı satırlarla oluştu | ✅ |
| 11 | **Dinlemeyi Başlat** → şerit kırmızı `DİNLİYOR`, Başlat/WAV/dil pasif, Durdur aktif; **Durdur** → `DİNLEME KAPALI`, "Dinleme durduruldu." | ✅ |
| 12 | Dinleme sırasında mikrofondan 6 sn ses gelmeyince uyarı: "⚠ Mikrofondan ses gelmiyor…" | ✅ |
| 13 | Dinlerken TTS ile hoparlörden İngilizce metin okundu (hoparlör → mikrofon döngüsü denemesi) | ⚠️ Mikrofon seviyesi 0 kaldı, tanıma olmadı (o sırada mikrofon kapalıydı) |
| 14 | **Gerçek mikrofon testi (kullanıcı, 28.11.2026 17:14–17:16):** Kullanıcı mikrofonu açıp İngilizce konuştu; uygulama sesi aldı ve 10 sonucu zaman damgası + güven oranıyla listeledi | ✅ Çalışıyor, ⚠️ doğruluk düşük (aşağıya bkz.) |

### Gerçek mikrofon testi ayrıntıları (serbest dikte modu)

Kullanıcının ekran fotoğrafındaki sonuçlardan örnekler:

| Zaman | Tanınan metin | Güven |
|---|---|---|
| 17:14:36 | crimes and | %0 |
| 17:14:59 | new and more | %6 |
| 17:16:03 | law at a rate want to **I would like to talk about the** actual rocket attacks and ERN La Rosa Loren L | %4 |
| 17:16:09 | Akron Mario **I wake up early** at a cocky | %3 |
| 17:16:21 | or eat at **technology makes our lives easier because it** all out content or out where all | %6 |
| 17:16:35 | I have a far broader or if it's generally been at odds … | %4 |

**Değerlendirme:** Mikrofon → tanıyıcı → metin alanı zinciri çalışıyor (gereksinim karşılandı); cümlelerin bir kısmı doğru tanındı ancak birçok kelime hatalı ve güven %0–6 aralığında. Nedenleri:
- System.Speech'in masaüstü tanıyıcısı (SAPI 5) **eğitilmemiş** genel bir ses profiliyle serbest dikte yapıyor; bu motorun dikte güven değerleri doğru tanınan cümlelerde bile çok düşük çıkar.
- Bilgisayarda yalnızca **en-US** tanıyıcı var; anadili İngilizce olmayan aksanlarda hata oranı artar.
- Dahili dizüstü mikrofonu, ortam gürültüsü ve mikrofona uzaklık.
- Varsayılan cümle sonu sessizliği (~150 ms) konuşmayı anlamsız parçalara bölüyordu.

### Doğruluk iyileştirmeleri (bu testten sonra eklendi)

| İyileştirme | Açıklama |
|---|---|
| **Tanıma modu seçimi** | *Serbest dikte* / *Yalnızca ifade listesi* / *İfade listesi + serbest dikte (önerilen, varsayılan)*. İfade listesi (`Choices` dilbilgisi) en yüksek önceliğe (Priority 127) sahip; listedeki ifadeler dikteye göre çok daha yüksek doğruluk ve güvenle tanınır, liste dışı konuşma dikteyle yazılmaya devam eder. |
| **İfade listesi düzenleyici** | "İfade Listesi..." penceresinden her satıra bir ifade (16 varsayılan İngilizce ifade: *hello, what time is it, open the window* …). İfade listesinden gelen sonuçlar yeşil ve "ifade listesi" etiketiyle gösterilir. |
| **Sessizlik süreleri** | `EndSilenceTimeout` 700 ms, `EndSilenceTimeoutAmbiguous` 1000 ms: cümleler artık kısa duraksamalarda bölünmüyor; `InitialSilenceTimeout`/`BabbleTimeout` kapalı. |
| **"Sesimi Tanıt (Windows)"** | Windows konuşma eğitimi sihirbazını (`SpeechUXWiz.exe UserTraining`) veya Konuşma Tanıma denetim masasını açar; eğitim, kullanıcının ses profilini oluşturarak serbest dikte doğruluğunu artırır. |

### İyileştirmelerin doğrulanması

| Ölçüm | Serbest dikte | İfade listesi + dikte |
|---|---|---|
| "what time is it" (TTS kaydı) | `What time is it`, güven **%63** | `what time is it`, güven **%87**, kaynak: ifade listesi |
| "open the window" (yalnızca ifade listesi modu) | — | `open the window`, güven **%95** |
| Liste dışı cümle "Hello world. Today is a good day." | `hello world today is a good day` | `hello world today is a good day` (dikteyle) |
| Gerçek mikrofon, kullanıcı (serbest dikte, 28.11) | güven **%0–6**, kelimelerin bir kısmı hatalı | henüz gerçek sesle denenmedi |

Sonuç: ifade listesindeki ifadeler için güven %63 → %87'ye yükseldi ve sonuç doğrudan listedeki doğru yazımla döndü; liste dışı konuşma dikteyle tanınmaya devam ediyor. Derleme 0 hata / 0 uyarı, 13/13 test geçti.

## Hata düzeltmeleri (test sırasında bulunan)

0. (29.11) "İfade Listesi" penceresi yüksek DPI'da (ekran ölçeği %200) çok küçük açılıyor, açıklama metni kesiliyordu → pencere boyutları ekran DPI'ına göre ölçekleniyor; düzeltme sonrası pencere ve metin tam göründü. Aynı oturumda "Sesimi Tanıt (Windows)" düğmesi Windows konuşma eğitimi sihirbazını başarıyla açtı; "İfade listesi + dikte" modunda WAV'dan tanımada ifadeler %82–89, dikte cümlesi %74 güvenle tanındı (ekran görüntüsü 01).

1. Okuma bittikten/durdurulduktan sonra okunan kelimelerin arkasında **gri iz** kalıyordu (salt-okunur RichTextBox'ın arka plan rengi geri yazılıyordu) → arka plan beyaz olarak sabitlendi.
2. **WAV Kaydet** sırasında da kelime vurgusu oluşuyor ve son kelime vurgulu kalıyordu → kelime ilerleme olayı yalnızca hoparlörden okumada iletiliyor.
3. Dinleme durdurulduktan sonra "Dinleniyor… Konuşmaya başlayın." yazısı kalıyordu → "Dinleme durduruldu." olarak güncelleniyor.
4. Hız/ses etiketleri kaydırıcılarla hizasızdı → hizalandı.
5. Eklenen: **TXT Kaydet** (isteğe bağlı gereksinim) ve sessiz mikrofon uyarısı.

## 4. Test Edilemeyenler / Açık Noktalar

- ✅ **Gerçek insan sesiyle mikrofondan tanıma** kullanıcı tarafından doğrulandı (Bölüm 3, #14). İlk otomatik denemelerde seviye 0 idi çünkü mikrofon kapalıydı; uygulama bu durumu 6 sn sonra uyarıyla bildiriyor.
- ⚠️ Serbest dikte doğruluğu düşük (güven %0–6). İfade listesi modunun gerçek mikrofonla doğruluğu **henüz test edilmedi** (TTS kayıtlarıyla doğrulandı: %87–95); kullanıcının mikrofonla "what time is it", "open the window" gibi ifadeleri söyleyerek denemesi önerilir.
- Ses çıkışının **duyulabilir** olduğu uzaktan dinlenemedi; okuma durum olayları, kelime ilerlemesi ve WAV çıktıları doğrulandı.
- "Microsoft David / Mark / Zira" (Desktop olmayan OneCore) sesleri listede görünüyor; arayüzde yalnızca David Desktop ve Zira Desktop ile okuma denendi.
- Mikrofonu olmayan bir bilgisayarda hata mesajı yolu (`"Mikrofon bulunamadı veya kullanılamıyor…"`) bu makinede tetiklenemedi; kod ve test bu durumu kapsıyor.
