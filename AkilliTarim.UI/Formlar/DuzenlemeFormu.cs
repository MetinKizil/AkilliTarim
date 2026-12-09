using DevExpress.Utils.Layout;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Formlar;

/// <summary>
/// Tüm düzenleme pencerelerinin ortak tabanı: alt düğmeler, etiket-alan satırları ve hata gösterimi.
/// Alt sınıflar yalnızca alanlarını ekler ve <see cref="KaydetmeyiDene"/> metodunu yazar.
/// </summary>
public abstract class DuzenlemeFormu : XtraForm
{
    private readonly TablePanel _alanlar = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly SimpleButton _tamam = new();
    private readonly SimpleButton _iptal = new() { Text = "İptal", DialogResult = DialogResult.Cancel };

    protected PanelControl Icerik { get; } = new() { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

    protected DuzenlemeFormu(string baslik, string tamamYazisi, int genislik, int yukseklik)
    {
        Text = baslik;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(LogicalToDeviceUnits(genislik), LogicalToDeviceUnits(yukseklik));

        _alanlar.Columns.Add(new TablePanelColumn(TablePanelEntityStyle.Absolute, LogicalToDeviceUnits(130)));
        _alanlar.Columns.Add(new TablePanelColumn(TablePanelEntityStyle.Relative, 1));
        Icerik.Padding = new Padding(LogicalToDeviceUnits(16));
        Icerik.Controls.Add(_alanlar);

        _tamam.Text = tamamYazisi;
        foreach (var dugme in new[] { _tamam, _iptal })
        {
            dugme.Dock = DockStyle.Right;
            dugme.Width = LogicalToDeviceUnits(110);
        }
        var altBolum = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = LogicalToDeviceUnits(54),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(LogicalToDeviceUnits(16), LogicalToDeviceUnits(10), LogicalToDeviceUnits(16), LogicalToDeviceUnits(12))
        };
        altBolum.Controls.Add(_tamam);
        altBolum.Controls.Add(new PanelControl { Dock = DockStyle.Right, Width = LogicalToDeviceUnits(8), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder });
        altBolum.Controls.Add(_iptal);

        Controls.Add(Icerik);
        Controls.Add(altBolum);
        AcceptButton = _tamam;
        CancelButton = _iptal;
        _tamam.Click += (_, _) => Kaydet();
    }

    /// <summary>Girdileri doğrular ve kaydeder. Kullanıcı vazgeçerse false döner; geçersiz girdide ArgumentException fırlatır.</summary>
    protected abstract bool KaydetmeyiDene();

    /// <summary>Etiket ve düzenleyiciyi yeni bir satır olarak ekler.</summary>
    protected void Satir(string etiket, Control duzenleyici, int? yukseklik = null)
    {
        int satir = _alanlar.Rows.Count;
        _alanlar.Rows.Add(yukseklik is { } y
            ? new TablePanelRow(TablePanelEntityStyle.Absolute, LogicalToDeviceUnits(y))
            : new TablePanelRow(TablePanelEntityStyle.AutoSize, 0));

        var yazi = new LabelControl { Text = etiket, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 8, 6) };
        yazi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        duzenleyici.Dock = DockStyle.Fill;
        duzenleyici.Margin = new Padding(0, 3, 0, 3);
        _alanlar.Controls.Add(yazi);
        _alanlar.Controls.Add(duzenleyici);
        _alanlar.SetCell(yazi, satir, 0);
        _alanlar.SetCell(duzenleyici, satir, 1);
    }

    private void Kaydet()
    {
        try
        {
            if (KaydetmeyiDene()) DialogResult = DialogResult.OK;
        }
        catch (ArgumentException hata)
        {
            XtraMessageBox.Show(this, hata.Message, "Geçersiz değer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, $"Kaydedilemedi: {hata.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
