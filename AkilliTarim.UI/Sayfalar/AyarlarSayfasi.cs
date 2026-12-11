using AkilliTarim.Core.Modeller;
using AkilliTarim.UI.Formlar;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>Sensör ölçüm sıklığı, hava simülasyonu ve her ölçüm için ideal aralıklar.</summary>
public class AyarlarSayfasi : Sayfa
{
    private readonly ToggleSwitch _otomatik = new();
    private readonly RadioGroup _hava = new();
    private readonly GridControl _aralikTablosu = new() { Dock = DockStyle.Fill };
    private bool _yaziliyor;

    public AyarlarSayfasi(TarlaOturumu oturum)
        : base(oturum, "Ayarlar", "Ölçüm sıklığı, hava simülasyonu ve uyarıların dayandığı ideal aralıklar.")
    {
        _otomatik.Properties.OnText = "Açık: her dakika yeni ölçüm alınır";
        _otomatik.Properties.OffText = "Kapalı: yalnızca \"Şimdi ölç\" ile";
        _otomatik.Properties.AutoWidth = true;
        _otomatik.Properties.Appearance.Font = new Font(Tasarim.Yazi, 9.75f);
        _otomatik.Toggled += (_, _) => { if (!_yaziliyor) Oturum.OtomatikOlcum = _otomatik.IsOn; };
        var sensorler = Tasarim.DugmeSiras(false, _otomatik, Tasarim.Dugme("Şimdi ölç", Simgeler.Yenile, Olc));

        foreach (var hava in Enum.GetValues<HavaDurumu>())
            _hava.Properties.Items.Add(new RadioGroupItem(hava, Gosterim.Hava(hava)));
        _hava.Properties.Columns = 3;
        _hava.Properties.Appearance.Font = new Font(Tasarim.Yazi, 9.75f);
        _hava.Properties.Appearance.BackColor = Color.Transparent;
        _hava.Properties.Appearance.Options.UseBackColor = true;
        _hava.Properties.BorderStyle = BorderStyles.NoBorder;
        _hava.Width = Tasarim.P(420);
        _hava.Height = Tasarim.P(30);
        _hava.SelectedIndexChanged += (_, _) => { if (!_yaziliyor && _hava.EditValue is HavaDurumu h) Oturum.HavaAyarla(h); };
        var havaSirasi = Tasarim.DugmeSiras(false, _hava);

        var gorunum = Tasarim.TabloKur(_aralikTablosu, "");
        gorunum.DoubleClick += (_, _) => Duzenle();
        var duzenle = Tasarim.DugmeSiras(false, Tasarim.Dugme("Aralıkları düzenle", Simgeler.Kalem, Duzenle));
        duzenle.Dock = DockStyle.Bottom;
        duzenle.Padding = Tasarim.P(0, 12, 0, 0);

        var aralikKutusu = Tasarim.Panel();
        aralikKutusu.Dock = DockStyle.Left;
        aralikKutusu.Width = Tasarim.P(620);
        aralikKutusu.Controls.Add(_aralikTablosu);
        aralikKutusu.Controls.Add(duzenle);

        Icerik.Controls.Add(aralikKutusu);
        Tasarim.Diz(Icerik, null,
            Tasarim.BolumBasligi("Sensörler"), Tasarim.Bosluk(10), sensorler,
            Tasarim.Bosluk(Tasarim.BolumArasi + 8),
            Tasarim.BolumBasligi("Hava durumu (simülasyon)"), Tasarim.Bosluk(4),
            Tasarim.Aciklama("Sensör simülasyonu seçilen havaya göre nemi değiştirir: kurakta toprak hızla kurur, yağmurda nemlenir."),
            Tasarim.Bosluk(8), havaSirasi,
            Tasarim.Bosluk(Tasarim.BolumArasi + 8),
            Tasarim.BolumBasligi("İdeal aralıklar"), Tasarim.Bosluk(4),
            Tasarim.Aciklama("Değer bu aralığın dışına çıkınca uyarı verilir; sulama ve takviye miktarları aralığın ortasına göre hesaplanır."),
            Tasarim.Bosluk(10));

        Oturum.Yenilendi += Yaz;
        Oturum.AyarDegisti += Yaz;
    }

    private void Yaz()
    {
        _yaziliyor = true;
        _otomatik.IsOn = Oturum.OtomatikOlcum;
        _hava.EditValue = Oturum.Servis.Hava;
        _aralikTablosu.DataSource = Oturum.Araliklar
            .Select(a => new AralikSatiri(Gosterim.Baslik(a.Tur), a.Min, a.Max, a.Birim))
            .ToList();
        _yaziliyor = false;
    }

    private void Olc()
    {
        try { Oturum.Olc(); }
        catch (Exception hata) { Hata($"Ölçüm alınamadı: {hata.Message}"); }
    }

    private void Duzenle() => PencereAc(() => new AraliklarFormu(Oturum.Servis));
}
