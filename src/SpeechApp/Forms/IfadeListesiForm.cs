namespace SpeechApp.Forms;

/// <summary>İfade listesini (her satıra bir ifade) düzenlemek için basit iletişim penceresi.</summary>
public sealed class IfadeListesiForm : Form
{
    private readonly TextBox _txt = new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, AcceptsReturn = true,
        Font = new Font("Segoe UI", 10F)
    };

    public IReadOnlyList<string> Ifadeler =>
        _txt.Lines.Select(l => l.Trim()).Where(l => l.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public IfadeListesiForm(IEnumerable<string> mevcut)
    {
        Text = "İfade Listesi";
        StartPosition = FormStartPosition.CenterParent;
        // Kodla oluşturulan formda otomatik ölçekleme uygulanmadığı için boyutlar ekran DPI'ına göre
        // açıkça ölçeklenir (yüksek DPI'da pencere küçük ve metinler kesik görünüyordu).
        AutoScaleMode = AutoScaleMode.None;
        Font = new Font("Segoe UI", 9F);
        ClientSize = LogicalToDeviceUnits(new Size(460, 420));
        MinimumSize = LogicalToDeviceUnits(new Size(360, 320));
        MinimizeBox = MaximizeBox = false;
        ShowInTaskbar = false;

        var aciklama = new Label
        {
            Dock = DockStyle.Top, AutoSize = false, Height = LogicalToDeviceUnits(72), Padding = new Padding(4),
            Text = "Her satıra bir ifade yazın (tanıma dili İngilizce ise İngilizce). Bu ifadeler serbest dikteye göre çok daha " +
                   "yüksek doğrulukla tanınır. Ör: open the window, what time is it"
        };
        var tamam = new Button { Text = "Tamam", DialogResult = DialogResult.OK, AutoSize = true };
        var iptal = new Button { Text = "İptal", DialogResult = DialogResult.Cancel, AutoSize = true };
        var varsayilan = new Button { Text = "Varsayılana Dön", AutoSize = true };
        varsayilan.Click += (_, _) => _txt.Lines = SpeechApp.Core.KonusmaTanimaServisi.VarsayilanIfadeler.ToArray();
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(4) };
        alt.Controls.AddRange(new Control[] { iptal, tamam, varsayilan });

        Controls.Add(_txt);
        Controls.Add(aciklama);
        Controls.Add(alt);
        AcceptButton = null; // Enter satır ekler
        CancelButton = iptal;
        _txt.Lines = mevcut.ToArray();
    }
}
