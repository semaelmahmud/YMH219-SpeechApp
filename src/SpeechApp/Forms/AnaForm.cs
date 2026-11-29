using System.Diagnostics;
using System.Globalization;
using SpeechApp.Core;

namespace SpeechApp.Forms;

/// <summary>
/// Konuşma uygulaması ana penceresi:
///  - Sol: Metni sese dönüştürme (TTS) — Başlat / Duraklat-Devam / Durdur / Temizle, ses, hız, ses düzeyi
///  - Sağ: Sesi metne dönüştürme (STT) — mikrofondan dinleme, ses seviyesi göstergesi, WAV dosyasından tanıma
/// İş mantığı SpeechApp.Core'daki MetinOkuyucu ve KonusmaTanimaServisi sınıflarındadır.
/// </summary>
public partial class AnaForm : Form
{
    private readonly MetinOkuyucu _okuyucu = new();
    private readonly KonusmaTanimaServisi _tanima = new();
    private int _vurguBaslangic = -1, _vurguUzunluk;
    private List<string> _ifadeler = KonusmaTanimaServisi.VarsayilanIfadeler.ToList();

    public AnaForm()
    {
        InitializeComponent();

        // --- TTS ---
        foreach (var s in _okuyucu.Sesler) cmbSes.Items.Add(s);
        if (cmbSes.Items.Count > 0) cmbSes.SelectedItem = _okuyucu.SeciliSes;
        else UyariGoster("Bu bilgisayarda yüklü bir metin okuma (TTS) sesi bulunamadı.");
        trkHiz.Value = _okuyucu.Hiz;
        trkSesDuzeyi.Value = _okuyucu.SesDuzeyi;
        _okuyucu.DurumDegisti += (_, d) => UIda(() => OkumaDurumunuGoster(d));
        _okuyucu.KelimeOkunuyor += (_, k) => UIda(() => KelimeyiVurgula(k.Konum, k.Uzunluk));
        _okuyucu.OkumaBitti += (_, iptal) => UIda(() =>
        {
            VurguyuKaldir();
            Durum(iptal ? "Okuma durduruldu." : "Okuma tamamlandı.");
        });

        // --- STT ---
        var diller = KonusmaTanimaServisi.YukluDiller();
        foreach (var d in diller) cmbDil.Items.Add(new DilSecenegi(d));
        if (cmbDil.Items.Count > 0) cmbDil.SelectedIndex = 0;
        else lblTahmin.Text = "Bu bilgisayarda konuşma tanıyıcı yüklü değil (Windows Ayarlar > Zaman ve dil > Konuşma).";
        cmbMod.SelectedIndex = (int)TanimaModu.IfadeVeDikte;   // önerilen mod
        cmbMod.SelectedIndexChanged += (_, _) => _tanima.Mod = (TanimaModu)cmbMod.SelectedIndex;
        _tanima.Mod = TanimaModu.IfadeVeDikte;
        _tanima.Tanindi += (_, s) => UIda(() => TanimaEkle(s));
        _tanima.Tahmin += (_, t) => UIda(() => lblTahmin.Text = "Algılanıyor: " + t);
        _tanima.Anlasilamadi += (_, _) => UIda(() => lblTahmin.Text = "Konuşma algılandı ama anlaşılamadı, tekrar deneyin.");
        _tanima.SesSeviyesi += (_, s) => UIda(() => { _enYuksekSeviye = Math.Max(_enYuksekSeviye, s); pbSesSeviyesi.Value = Math.Clamp(s, 0, 100); lblSeviye.Text = $"Mikrofon seviyesi: {s}"; });
        _tanima.DurumDegisti += (_, d) => UIda(() => DinlemeDurumunuGoster(d));
        _tanima.GirisBitti += (_, _) => UIda(() => Durum("WAV dosyasının tanınması tamamlandı."));

        OkumaDurumunuGoster(OkumaDurumu.Hazir);
        DinlemeDurumunuGoster(DinlemeDurumu.Kapali);
    }

    // ===================================================================== TTS
    private void btnOku_Click(object? sender, EventArgs e)
    {
        try
        {
            if (cmbSes.SelectedItem is string ses) _okuyucu.SesSec(ses);
            VurguyuKaldir();
            _okuyucu.Oku(rtbMetin.Text);
            Durum($"Okunuyor ({_okuyucu.SeciliSes})...");
        }
        catch (SesIslemException ex) { Hata(ex.Message); }
    }

    private void btnDuraklat_Click(object? sender, EventArgs e)
    {
        if (_okuyucu.Durum == OkumaDurumu.Konusuyor) { _okuyucu.Duraklat(); Durum("Okuma duraklatıldı."); }
        else if (_okuyucu.Durum == OkumaDurumu.Duraklatildi) { _okuyucu.DevamEt(); Durum("Okuma devam ediyor..."); }
    }

    private void btnDurdur_Click(object? sender, EventArgs e) => _okuyucu.Durdur();

    private void btnTemizle_Click(object? sender, EventArgs e)
    {
        _okuyucu.Durdur();
        rtbMetin.Clear();
        rtbMetin.Focus();
        Durum("Metin temizlendi.");
    }

    private void btnWavKaydet_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(rtbMetin.Text)) { Hata("Kaydedilecek metin boş."); return; }
        saveWavDialog.FileName = $"seslendirme-{DateTime.Now:yyyyMMdd-HHmmss}.wav";
        if (saveWavDialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (cmbSes.SelectedItem is string ses) _okuyucu.SesSec(ses);
            _okuyucu.WavOlarakKaydet(rtbMetin.Text, saveWavDialog.FileName);
            Durum("WAV dosyası kaydedildi: " + saveWavDialog.FileName);
        }
        catch (SesIslemException ex) { Hata(ex.Message); }
    }

    private void trkHiz_Scroll(object? sender, EventArgs e) { _okuyucu.Hiz = trkHiz.Value; lblHiz.Text = $"Hız: {trkHiz.Value:+0;-0;0}"; }
    private void trkSesDuzeyi_Scroll(object? sender, EventArgs e) { _okuyucu.SesDuzeyi = trkSesDuzeyi.Value; lblSesDuzeyi.Text = $"Ses: {trkSesDuzeyi.Value}"; }

    private void OkumaDurumunuGoster(OkumaDurumu d)
    {
        (lblOkumaDurumu.Text, lblOkumaDurumu.BackColor) = d switch
        {
            OkumaDurumu.Konusuyor => ("🔊  KONUŞUYOR", Color.FromArgb(30, 140, 70)),
            OkumaDurumu.Duraklatildi => ("⏸  DURAKLATILDI", Color.DarkGoldenrod),
            _ => ("■  HAZIR", Color.FromArgb(110, 110, 110))
        };
        btnOku.Enabled = d == OkumaDurumu.Hazir;
        btnDuraklat.Enabled = d != OkumaDurumu.Hazir;
        btnDuraklat.Text = d == OkumaDurumu.Duraklatildi ? "▶ Devam Et" : "⏸ Duraklat";
        btnDurdur.Enabled = d != OkumaDurumu.Hazir;
        cmbSes.Enabled = btnWavKaydet.Enabled = d == OkumaDurumu.Hazir;
        rtbMetin.ReadOnly = d != OkumaDurumu.Hazir;
    }

    private void KelimeyiVurgula(int konum, int uzunluk)
    {
        VurguyuKaldir();
        if (konum < 0 || konum + uzunluk > rtbMetin.TextLength) return;
        rtbMetin.Select(konum, uzunluk);
        rtbMetin.SelectionBackColor = Color.Gold;
        rtbMetin.Select(konum + uzunluk, 0);
        _vurguBaslangic = konum; _vurguUzunluk = uzunluk;
    }

    private void VurguyuKaldir()
    {
        if (_vurguBaslangic < 0 || _vurguBaslangic + _vurguUzunluk > rtbMetin.TextLength) { _vurguBaslangic = -1; return; }
        int imlec = rtbMetin.SelectionStart;
        rtbMetin.Select(_vurguBaslangic, _vurguUzunluk);
        rtbMetin.SelectionBackColor = Color.White; // ReadOnly iken BackColor gri dönebilir
        rtbMetin.Select(imlec, 0);
        _vurguBaslangic = -1;
    }

    // ===================================================================== STT
    private void btnDinle_Click(object? sender, EventArgs e)
    {
        if (cmbDil.SelectedItem is not DilSecenegi dil) { Hata("Konuşma tanıyıcı yüklü değil."); return; }
        try
        {
            _tanima.MikrofondanBaslat(dil.Kultur, _ifadeler);
            lblTahmin.Text = "Dinleniyor... Konuşmaya başlayın.";
            _enYuksekSeviye = 0;
            tmrSessizlik.Start();
            Durum($"Mikrofon dinleniyor ({dil.Kultur.Name}).");
        }
        catch (SesIslemException ex) { Hata(ex.Message); }
    }

    private void btnDinlemeDurdur_Click(object? sender, EventArgs e)
    {
        _tanima.Durdur();
        Durum("Dinleme durduruldu.");
    }

    private void btnWavdanTani_Click(object? sender, EventArgs e)
    {
        if (cmbDil.SelectedItem is not DilSecenegi dil) { Hata("Konuşma tanıyıcı yüklü değil."); return; }
        if (openWavDialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _tanima.DosyadanBaslat(openWavDialog.FileName, dil.Kultur, _ifadeler);
            Durum("WAV dosyası tanınıyor: " + Path.GetFileName(openWavDialog.FileName));
        }
        catch (SesIslemException ex) { Hata(ex.Message); }
    }

    private void btnTanimaTemizle_Click(object? sender, EventArgs e)
    {
        rtbTaninan.Clear();
        lblTahmin.Text = "";
    }

    private void btnTaninaniOkut_Click(object? sender, EventArgs e)
    {
        if (rtbTaninan.SelectionLength > 0) rtbMetin.Text = rtbTaninan.SelectedText;
        else if (_sonTaninan is not null) rtbMetin.Text = _sonTaninan;
    }

    private string? _sonTaninan;

    private void btnIfadeler_Click(object? sender, EventArgs e)
    {
        using var f = new IfadeListesiForm(_ifadeler);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        _ifadeler = f.Ifadeler.ToList();
        Durum($"İfade listesi güncellendi ({_ifadeler.Count} ifade).");
    }

    /// <summary>
    /// Windows konuşma tanıma eğitim sihirbazını açar. System.Speech masaüstü tanıyıcısı kullanıcının ses profilini
    /// kullanır; eğitim, serbest dikte doğruluğunu belirgin şekilde artırır.
    /// </summary>
    private void btnEgitim_Click(object? sender, EventArgs e)
    {
        var sihirbaz = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "Speech", "SpeechUX", "SpeechUXWiz.exe");
        try
        {
            if (File.Exists(sihirbaz))
            {
                Process.Start(new ProcessStartInfo(sihirbaz, "UserTraining") { UseShellExecute = true });
                Durum("Windows konuşma eğitimi sihirbazı açıldı.");
            }
            else
            {
                Process.Start(new ProcessStartInfo("control.exe", "/name Microsoft.SpeechRecognition") { UseShellExecute = true });
                Durum("Konuşma tanıma denetim masası açıldı (eğitim sihirbazı bu Windows sürümünde bulunamadı).");
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Hata("Windows konuşma eğitimi açılamadı: " + ex.Message +
                 "\n\nBu Windows sürümünde 'Windows Konuşma Tanıma' kaldırılmış olabilir. Doğruluğu artırmak için 'İfade listesi' modunu kullanın.");
        }
    }
    private int _enYuksekSeviye;

    /// <summary>Dinleme başladıktan 6 sn sonra mikrofondan hiç ses gelmediyse kullanıcıyı uyarır.</summary>
    private void tmrSessizlik_Tick(object? sender, EventArgs e)
    {
        tmrSessizlik.Stop();
        if (_tanima.Durum == DinlemeDurumu.Dinliyor && _enYuksekSeviye == 0)
            lblTahmin.Text = "⚠ Mikrofondan ses gelmiyor. Mikrofon sessize alınmış, kapalı veya Windows gizlilik ayarlarında engellenmiş olabilir.";
    }

    private void btnTxtKaydet_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(rtbTaninan.Text)) { Hata("Kaydedilecek tanınmış metin yok."); return; }
        saveTxtDialog.FileName = $"taninan-metin-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
        if (saveTxtDialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            MetinDosyasi.Kaydet(saveTxtDialog.FileName, rtbTaninan.Text);
            Durum("Tanınan metin kaydedildi: " + saveTxtDialog.FileName);
        }
        catch (SesIslemException ex) { Hata(ex.Message); }
    }

    private void TanimaEkle(TanimaSonucu s)
    {
        _sonTaninan = s.Metin;
        // İfade listesinden gelen (yüksek güvenilirlikli) sonuçlar yeşil gösterilir.
        rtbTaninan.SelectionStart = rtbTaninan.TextLength;
        rtbTaninan.SelectionColor = s.IfadeListesinden ? Color.ForestGreen : rtbTaninan.ForeColor;
        rtbTaninan.AppendText(s + Environment.NewLine);
        rtbTaninan.SelectionColor = rtbTaninan.ForeColor;
        rtbTaninan.ScrollToCaret();
        lblTahmin.Text = "Son tanınan: " + s.Metin;
    }

    private void DinlemeDurumunuGoster(DinlemeDurumu d)
    {
        bool dinliyor = d == DinlemeDurumu.Dinliyor;
        lblDinlemeDurumu.Text = dinliyor ? "🎙  DİNLİYOR" : "■  DİNLEME KAPALI";
        lblDinlemeDurumu.BackColor = dinliyor ? Color.FromArgb(200, 30, 45) : Color.FromArgb(110, 110, 110);
        btnDinle.Enabled = btnWavdanTani.Enabled = cmbDil.Enabled = cmbMod.Enabled = btnIfadeler.Enabled = !dinliyor && cmbDil.Items.Count > 0;
        btnDinlemeDurdur.Enabled = dinliyor;
        if (!dinliyor)
        {
            tmrSessizlik.Stop();
            pbSesSeviyesi.Value = 0; lblSeviye.Text = "Mikrofon seviyesi: -";
            if (lblTahmin.Text.StartsWith("Dinleniyor") || lblTahmin.Text.StartsWith("Algılanıyor") || lblTahmin.Text.StartsWith("⚠ Mikrofon")) lblTahmin.Text = "Dinleme durduruldu.";
        }
    }

    // ===================================================================== Ortak
    private void UIda(Action a)
    {
        if (IsDisposed) return;
        try { if (InvokeRequired) BeginInvoke(a); else a(); } catch (InvalidOperationException) { }
    }

    private void Durum(string s) => lblDurum.Text = $"{DateTime.Now:HH:mm:ss}  {s}";

    private void Hata(string mesaj)
    {
        Durum("HATA: " + mesaj);
        MessageBox.Show(this, mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void UyariGoster(string s) => Durum(s);

    private void AnaForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _tanima.Dispose();
        _okuyucu.Dispose();
    }

    /// <summary>ComboBox'ta dili okunabilir göstermek için.</summary>
    private sealed record DilSecenegi(CultureInfo Kultur)
    {
        public override string ToString() => $"{Kultur.NativeName} ({Kultur.Name})";
    }
}
