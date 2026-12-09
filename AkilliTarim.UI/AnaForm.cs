using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.UI.Kontroller;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliTarim.UI;

/// <summary>Ana ekran: tarla haritası, parsel detayı ve bildirimler.</summary>
public class AnaForm : RibbonForm
{
    private const int OlcumAraligiMs = 60_000;
    private const int EnFazlaParsel = 8;

    private readonly TarlaServisi _servis;
    private readonly RibbonControl _serit = new();
    private readonly RibbonStatusBar _durumCubugu = new();
    private readonly BarStaticItem _durumYazisi = new();
    private readonly BarCheckItem _otomatikOlcum = new() { Caption = "Otomatik ölçüm (1 dk)", Checked = true };
    private readonly TarlaHaritasi _harita = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _parselBasligi = new();
    private readonly LabelControl _parselOzeti = new();
    private readonly GridControl _detayTablosu = new() { Dock = DockStyle.Fill };
    private readonly GridControl _bildirimTablosu = new() { Dock = DockStyle.Fill };
    private readonly GridView _detayGorunumu;
    private readonly GridView _bildirimGorunumu;
    private readonly AlertControl _balon = new();
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = OlcumAraligiMs };

    private List<ParselDurumu> _durumlar = [];
    private List<ParametreAraligi> _araliklar = [];
    private HashSet<(int Parsel, OlcumTuru Tur)> _bilinenKritikler = [];

    public AnaForm(TarlaServisi servis)
    {
        _servis = servis;
        _detayGorunumu = TabloKur(_detayTablosu);
        _bildirimGorunumu = TabloKur(_bildirimTablosu);

        Text = "Akıllı Zeytin Tarlası";
        Size = new Size(1280, 820);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;

        EkraniKur();
        SeritKur();
        OlaylariBagla();

        Yenile(balonGoster: false);
        SutunlariAyarla();
        _harita.SeciliParselId = _durumlar.OrderBy(d => d.VerimPuani).FirstOrDefault()?.Parsel.Id;
        DetayiGoster();
        _zamanlayici.Start();
    }

    private void SeritKur()
    {
        Ribbon = _serit;
        StatusBar = _durumCubugu;
        _durumCubugu.Ribbon = _serit;
        _serit.ShowApplicationButton = DefaultBoolean.False;
        _serit.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;

        var simdiOlc = new BarButtonItem { Caption = "Şimdi ölç" };
        simdiOlc.ImageOptions.ImageUri.Uri = "Refresh";
        simdiOlc.ItemClick += (_, _) => Olc();
        _otomatikOlcum.CheckedChanged += (_, _) => _zamanlayici.Enabled = _otomatikOlcum.Checked;

        var sensorGrubu = new RibbonPageGroup("Sensörler") { AllowTextClipping = false };
        sensorGrubu.ItemLinks.Add(simdiOlc);
        sensorGrubu.ItemLinks.Add(_otomatikOlcum);

        var havaGrubu = new RibbonPageGroup("Hava durumu (simülasyon)") { AllowTextClipping = false };
        foreach (var hava in Enum.GetValues<HavaDurumu>())
        {
            var dugme = new BarCheckItem { Caption = Gosterim.Hava(hava), GroupIndex = 1, Checked = hava == _servis.Hava };
            dugme.CheckedChanged += (_, _) =>
            {
                if (!dugme.Checked) return;
                _servis.Hava = hava;
                DurumCubugunuYaz();
            };
            _serit.Items.Add(dugme);
            havaGrubu.ItemLinks.Add(dugme);
        }

        _serit.Items.AddRange([simdiOlc, _otomatikOlcum, _durumYazisi]);
        var sayfa = new RibbonPage("Tarla");
        sayfa.Groups.AddRange([sensorGrubu, havaGrubu]);
        _serit.Pages.Add(sayfa);
        _durumCubugu.ItemLinks.Add(_durumYazisi);

        Controls.Add(_serit);
        Controls.Add(_durumCubugu);
    }

    private void EkraniKur()
    {
        var haritaKutusu = new GroupControl { Text = "Zeytin tarlası (6 x 6 parsel)", Dock = DockStyle.Fill };
        var aciklama = new LabelControl
        {
            Text = "Renk verim puanını gösterir:  yeşil 80-100,  sarı 50-79,  kırmızı 0-49.  Alttaki kısaltmalar eksik ya da fazla olan değerlerdir.",
            Dock = DockStyle.Bottom,
            Padding = new Padding(8, 4, 8, 6),
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        haritaKutusu.Controls.Add(_harita);
        haritaKutusu.Controls.Add(aciklama);

        _parselBasligi.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 14, FontStyle.Bold);
        _parselBasligi.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _parselBasligi.Dock = DockStyle.Top;
        _parselBasligi.Padding = new Padding(8, 8, 8, 2);
        _parselOzeti.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _parselOzeti.Dock = DockStyle.Top;
        _parselOzeti.Padding = new Padding(8, 2, 8, 8);

        var detayKutusu = new GroupControl { Text = "Parsel detayı", Dock = DockStyle.Fill };
        detayKutusu.Controls.Add(_detayTablosu);
        detayKutusu.Controls.Add(_parselOzeti);
        detayKutusu.Controls.Add(_parselBasligi);

        var ustBolum = new SplitContainerControl { Dock = DockStyle.Fill, FixedPanel = SplitFixedPanel.Panel2 };
        ustBolum.Panel1.Controls.Add(haritaKutusu);
        ustBolum.Panel2.Controls.Add(detayKutusu);

        var bildirimKutusu = new GroupControl { Text = "Bildirimler", Dock = DockStyle.Fill };
        bildirimKutusu.Controls.Add(_bildirimTablosu);

        var anaBolum = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, FixedPanel = SplitFixedPanel.Panel2 };
        anaBolum.Panel1.Controls.Add(ustBolum);
        anaBolum.Panel2.Controls.Add(bildirimKutusu);

        Controls.Add(anaBolum);
        Load += (_, _) =>
        {
            ustBolum.SplitterPosition = 430;
            anaBolum.SplitterPosition = 190;
        };
    }

    private void OlaylariBagla()
    {
        _zamanlayici.Tick += (_, _) => Olc();
        _harita.ParselSecildi += (_, _) => DetayiGoster();

        _bildirimGorunumu.RowClick += (_, e) =>
        {
            if (_bildirimGorunumu.GetRow(e.RowHandle) is BildirimSatiri satir)
            {
                _harita.SeciliParselId = satir.ParselId;
                DetayiGoster();
            }
        };

        _bildirimGorunumu.RowCellStyle += (_, e) =>
        {
            if (_bildirimGorunumu.GetRow(e.RowHandle) is BildirimSatiri { Kritik: true })
                e.Appearance.ForeColor = Gosterim.Kotu;
        };

        _detayGorunumu.RowCellStyle += (_, e) =>
        {
            if (_detayGorunumu.GetRow(e.RowHandle) is not DetaySatiri { Seviye: { } seviye }) return;
            e.Appearance.ForeColor = seviye == UyariSeviyesi.Kritik ? Gosterim.Kotu : Color.FromArgb(230, 120, 0);
            e.Appearance.FontStyleDelta = FontStyle.Bold;
        };

        FormClosing += (_, _) => _zamanlayici.Stop();
    }

    /// <summary>Sensörlerden yeni ölçüm alır ve ekranı günceller.</summary>
    private void Olc()
    {
        try
        {
            _servis.Ilerlet();
            Yenile(balonGoster: true);
        }
        catch (Exception hata)
        {
            _zamanlayici.Stop();
            _otomatikOlcum.Checked = false;
            XtraMessageBox.Show(this, $"Ölçüm alınamadı, otomatik ölçüm durduruldu.\n{hata.Message}", "Ölçüm hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Yenile(bool balonGoster)
    {
        _araliklar = _servis.Araliklar();
        _durumlar = _servis.Durumlar();
        _harita.Guncelle(_durumlar);

        var bildirimler = _durumlar
            .SelectMany(d => d.Uyarilar.Select(u => (Durum: d, Uyari: u)))
            .OrderByDescending(x => x.Uyari.Seviye).ThenBy(x => x.Durum.Parsel.Numara)
            .Select(x => new BildirimSatiri(x.Durum.Parsel.Numara, Gosterim.Seviye(x.Uyari.Seviye), x.Uyari.Mesaj,
                x.Durum.Parsel.Id, x.Uyari.Seviye == UyariSeviyesi.Kritik))
            .ToList();
        _bildirimTablosu.DataSource = bildirimler;

        var kritikler = _durumlar.SelectMany(d => d.Uyarilar)
            .Where(u => u.Seviye == UyariSeviyesi.Kritik).ToList();
        if (balonGoster) YeniKritikleriBildir(kritikler);
        _bilinenKritikler = kritikler.Select(u => (u.ParselNumara, u.Tur)).ToHashSet();

        DetayiGoster();
        DurumCubugunuYaz();
    }

    private void YeniKritikleriBildir(List<Uyari> kritikler)
    {
        // Her ölçümde en fazla bir balon: tek uyarıysa kendisi, birden fazlaysa özet.
        var yeniler = kritikler.Where(u => !_bilinenKritikler.Contains((u.ParselNumara, u.Tur))).ToList();
        if (yeniler.Count == 0) return;

        foreach (var eski in _balon.AlertFormList.ToList()) eski.Close();
        if (yeniler.Count == 1)
        {
            _balon.Show(this, $"Parsel {yeniler[0].ParselNumara}: kritik uyarı", yeniler[0].Mesaj);
            return;
        }
        var parseller = yeniler.Select(u => u.ParselNumara).Distinct().OrderBy(n => n).ToList();
        string liste = string.Join(", ", parseller.Take(EnFazlaParsel)) + (parseller.Count > EnFazlaParsel ? " ..." : "");
        _balon.Show(this, $"{yeniler.Count} yeni kritik uyarı", $"Parseller: {liste}{Environment.NewLine}Ayrıntılar bildirim listesinde.");
    }

    private void DetayiGoster()
    {
        var durum = _durumlar.FirstOrDefault(d => d.Parsel.Id == _harita.SeciliParselId);
        if (durum == null)
        {
            _parselBasligi.Text = "Parsel seçilmedi";
            _parselOzeti.Text = "Ayrıntıları görmek için haritada bir parsele tıklayın.";
            _detayTablosu.DataSource = null;
            return;
        }

        var olcum = durum.Olcum;
        _parselBasligi.Text = $"Parsel {durum.Parsel.Numara}";
        _parselOzeti.Text = $"Verim puanı: {durum.VerimPuani}/100\n" +
                            $"Ağaç sayısı: {durum.Parsel.AgacSayisi}\n" +
                            $"Son ölçüm: {olcum.Zaman:dd.MM.yyyy HH:mm:ss}";

        _detayTablosu.DataSource = _araliklar.Select(a =>
        {
            double deger = olcum.DegerAl(a.Tur);
            var uyari = durum.Uyarilar.FirstOrDefault(u => u.Tur == a.Tur);
            string durumYazisi = uyari == null ? "İdeal"
                : $"{(deger < a.Min ? "Düşük" : "Yüksek")} ({Gosterim.Seviye(uyari.Seviye).ToLower()})";
            return new DetaySatiri(Gosterim.Baslik(a.Tur), $"{deger:0.##} {a.Birim}".Trim(),
                $"{a.Min:0.##} - {a.Max:0.##} {a.Birim}".Trim(), durumYazisi, uyari?.Seviye);
        }).ToList();
    }

    private void DurumCubugunuYaz()
    {
        if (_durumlar.Count == 0) return;
        _durumYazisi.Caption =
            $"Son ölçüm: {_durumlar.Max(d => d.Olcum.Zaman):HH:mm:ss}    " +
            $"Hava: {Gosterim.Hava(_servis.Hava)}    " +
            $"Ortalama verim: {_durumlar.Average(d => d.VerimPuani):0}/100    " +
            $"Sorunlu parsel: {_durumlar.Count(d => d.Uyarilar.Count > 0)}";
    }

    private void SutunlariAyarla()
    {
        // Otomatik genişlikte oranlar korunur: dar sayı/seviye, geniş mesaj sütunu.
        if (_bildirimGorunumu.Columns.Count == 0) _bildirimGorunumu.PopulateColumns();
        _bildirimGorunumu.Columns[nameof(BildirimSatiri.Parsel)].Width = 60;
        _bildirimGorunumu.Columns[nameof(BildirimSatiri.Seviye)].Width = 80;
        _bildirimGorunumu.Columns[nameof(BildirimSatiri.Mesaj)].Width = 700;
    }

    private static GridView TabloKur(GridControl tablo)
    {
        var gorunum = new GridView(tablo);
        tablo.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        return gorunum;
    }
}
