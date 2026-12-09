using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.UI.Kontroller;
using DevExpress.Utils;
using DevExpress.Utils.Layout;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;

namespace AkilliTarim.UI;

/// <summary>Ana ekran: özet kartlar, 2B/3B tarla, parsel detayı ve bildirimler.</summary>
public class AnaForm : RibbonForm
{
    private const int OlcumAraligiMs = 60_000;
    private const int EnFazlaParsel = 8;

    private readonly TarlaServisi _servis;
    private readonly RibbonControl _serit = new();
    private readonly RibbonStatusBar _durumCubugu = new();
    private readonly BarStaticItem _durumYazisi = new();
    private readonly BarToggleSwitchItem _otomatikOlcum = new() { Caption = "Otomatik ölçüm (1 dk)", Checked = true };

    private readonly TarlaHaritasi _harita2B = new() { Dock = DockStyle.Fill };
    private readonly TarlaHaritasi3B _harita3B = new() { Dock = DockStyle.Fill };
    private readonly ITarlaGorunumu[] _gorunumler;

    private readonly OzetKarti _verimKarti = new("Ortalama verim");
    private readonly OzetKarti _sorunKarti = new("Sorunlu parsel");
    private readonly OzetKarti _kritikKarti = new("Kritik uyarı");
    private readonly OzetKarti _havaKarti = new("Hava durumu");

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
    private int? _seciliParselId;

    public AnaForm(TarlaServisi servis)
    {
        _servis = servis;
        _gorunumler = [_harita2B, _harita3B];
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
        ParselSec(_durumlar.OrderBy(d => d.VerimPuani).FirstOrDefault()?.Parsel.Id);
        _zamanlayici.Start();
    }

    // ---------- Ekran düzeni ----------

    private void SeritKur()
    {
        Ribbon = _serit;
        StatusBar = _durumCubugu;
        _durumCubugu.Ribbon = _serit;
        _serit.ShowApplicationButton = DefaultBoolean.False;
        _serit.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;
        _serit.RibbonStyle = RibbonControlStyle.OfficeUniversal; // tek satırlık kompakt şerit

        var simdiOlc = new BarButtonItem { Caption = "Şimdi ölç", RibbonStyle = RibbonItemStyles.SmallWithText };
        simdiOlc.ImageOptions.SvgImage = Simgeler.Yenile;
        simdiOlc.ItemClick += (_, _) => Olc();
        _otomatikOlcum.CheckedChanged += (_, _) => _zamanlayici.Enabled = _otomatikOlcum.Checked;

        var sensorGrubu = new RibbonPageGroup("Sensörler") { AllowTextClipping = false };
        sensorGrubu.ItemLinks.Add(simdiOlc);
        sensorGrubu.ItemLinks.Add(_otomatikOlcum);

        var havaGrubu = new RibbonPageGroup("Hava durumu (simülasyon)") { AllowTextClipping = false };
        foreach (var hava in Enum.GetValues<HavaDurumu>())
        {
            var dugme = new BarCheckItem
            {
                Caption = Gosterim.Hava(hava),
                GroupIndex = 1,
                Checked = hava == _servis.Hava,
                RibbonStyle = RibbonItemStyles.SmallWithText
            };
            dugme.ImageOptions.SvgImage = hava switch
            {
                HavaDurumu.Yagmur => Simgeler.Yagmur,
                HavaDurumu.Kuraklik => Simgeler.Kurak,
                _ => Simgeler.Normal
            };
            dugme.CheckedChanged += (_, _) =>
            {
                if (!dugme.Checked) return;
                _servis.Hava = hava;
                OzetiYaz();
            };
            _serit.Items.Add(dugme);
            havaGrubu.ItemLinks.Add(dugme);
        }

        var sifirla = new BarButtonItem { Caption = "3B görünümü sıfırla", RibbonStyle = RibbonItemStyles.SmallWithText };
        sifirla.ImageOptions.SvgImage = Simgeler.Kup;
        sifirla.ItemClick += (_, _) => _harita3B.GorunumuSifirla();
        var gorunumGrubu = new RibbonPageGroup("Görünüm") { AllowTextClipping = false };
        gorunumGrubu.ItemLinks.Add(sifirla);

        _serit.Items.AddRange([simdiOlc, _otomatikOlcum, sifirla, _durumYazisi]);
        var sayfa = new RibbonPage("Tarla");
        sayfa.Groups.AddRange([sensorGrubu, havaGrubu, gorunumGrubu]);
        _serit.Pages.Add(sayfa);
        _durumCubugu.ItemLinks.Add(_durumYazisi);

        Controls.Add(_serit);
        Controls.Add(_durumCubugu);
    }

    private void EkraniKur()
    {
        // Üstte dört özet kartı
        var kartlar = new TablePanel { Dock = DockStyle.Top, Padding = new Padding(6, 6, 6, 0) };
        kartlar.Rows.Add(new TablePanelRow(TablePanelEntityStyle.Relative, 1));
        OzetKarti[] tumKartlar = [_verimKarti, _sorunKarti, _kritikKarti, _havaKarti];
        for (int i = 0; i < tumKartlar.Length; i++)
        {
            kartlar.Columns.Add(new TablePanelColumn(TablePanelEntityStyle.Relative, 1));
            kartlar.Controls.Add(tumKartlar[i]);
            kartlar.SetCell(tumKartlar[i], 0, i);
        }

        // Ortada 2B / 3B sekmeleri
        var aciklama = new LabelControl
        {
            Text = "Renk verim puanını gösterir: puan düştükçe zeytin yeşilinden hardala, oradan kiremit rengine geçer.   " +
                   "Alttaki kısaltmalar sorunlu değerlerdir.  Ayrıntı için parselin üzerine gelin.",
            Dock = DockStyle.Bottom,
            Padding = new Padding(10, 4, 10, 8),
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        aciklama.Appearance.ForeColor = Color.DimGray;
        var sayfa2B = new XtraTabPage { Text = "Harita (2B)" };
        sayfa2B.Controls.Add(_harita2B);
        sayfa2B.Controls.Add(aciklama);
        var sayfa3B = new XtraTabPage { Text = "Tarla (3B)" };
        sayfa3B.Controls.Add(_harita3B);
        var sekmeler = new XtraTabControl { Dock = DockStyle.Fill };
        sekmeler.TabPages.AddRange([sayfa2B, sayfa3B]);

        // Sağda parsel detayı
        _parselBasligi.AllowHtmlString = true;
        _parselBasligi.Appearance.Font = new Font("Segoe UI", 11);
        _parselOzeti.Appearance.ForeColor = Color.DimGray;
        foreach (var (etiket, ust, alt) in new[] { (_parselBasligi, 8, 0), (_parselOzeti, 0, 8) })
        {
            etiket.AutoSizeMode = LabelAutoSizeMode.Vertical;
            etiket.Dock = DockStyle.Top;
            etiket.Padding = new Padding(12, ust, 12, alt);
        }
        var detayKutusu = new GroupControl { Text = "Parsel detayı", Dock = DockStyle.Fill };
        detayKutusu.Controls.Add(_detayTablosu);
        detayKutusu.Controls.Add(_parselOzeti);
        detayKutusu.Controls.Add(_parselBasligi);

        var bildirimKutusu = new GroupControl { Text = "Bildirimler", Dock = DockStyle.Fill };
        bildirimKutusu.Controls.Add(_bildirimTablosu);

        // Sağ sütun: üstte parsel detayı, altta bildirimler
        var sagSutun = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, FixedPanel = SplitFixedPanel.Panel2 };
        sagSutun.Panel1.Controls.Add(detayKutusu);
        sagSutun.Panel2.Controls.Add(bildirimKutusu);

        // Solda tarla tüm yüksekliği kullanır
        var anaBolum = new SplitContainerControl { Dock = DockStyle.Fill, FixedPanel = SplitFixedPanel.Panel2, Padding = new Padding(6) };
        anaBolum.Panel1.Controls.Add(sekmeler);
        anaBolum.Panel2.Controls.Add(sagSutun);

        Controls.Add(anaBolum);
        Controls.Add(kartlar);
        Load += (_, _) =>
        {
            kartlar.Height = LogicalToDeviceUnits(100);
            anaBolum.SplitterPosition = LogicalToDeviceUnits(600);
            sagSutun.SplitterPosition = LogicalToDeviceUnits(205); // bildirim yüksekliği
        };
    }

    private void OlaylariBagla()
    {
        _zamanlayici.Tick += (_, _) => Olc();
        foreach (var gorunum in _gorunumler)
            gorunum.ParselSecildi += (_, durum) => ParselSec(durum.Parsel.Id);

        _bildirimGorunumu.RowClick += (_, e) =>
        {
            if (_bildirimGorunumu.GetRow(e.RowHandle) is BildirimSatiri satir) ParselSec(satir.ParselId);
        };
        _bildirimGorunumu.CustomDrawCell += (_, e) =>
        {
            if (e.Column.FieldName != nameof(BildirimSatiri.Seviye)
                || _bildirimGorunumu.GetRow(e.RowHandle) is not BildirimSatiri satir) return;
            SeviyeCiz(e, Gosterim.SeviyeRengi(satir.SeviyeTuru), satir.Seviye);
        };

        _detayGorunumu.CustomDrawCell += (_, e) =>
        {
            if (_detayGorunumu.GetRow(e.RowHandle) is not DetaySatiri satir) return;
            if (e.Column.FieldName == nameof(DetaySatiri.Konum)) OlcekCiz(e, satir);
            else if (e.Column.FieldName == nameof(DetaySatiri.Durum)) SeviyeCiz(e, Gosterim.SeviyeRengi(satir.Seviye), satir.Durum);
        };

        FormClosing += (_, _) => _zamanlayici.Stop();
    }

    // ---------- Veri ve güncelleme ----------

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
        foreach (var gorunum in _gorunumler) gorunum.Guncelle(_durumlar);

        _bildirimTablosu.DataSource = _durumlar
            .SelectMany(d => d.Uyarilar.Select(u => (Durum: d, Uyari: u)))
            .OrderByDescending(x => x.Uyari.Seviye).ThenBy(x => x.Durum.Parsel.Numara)
            .Select(x => new BildirimSatiri(Gosterim.Seviye(x.Uyari.Seviye), x.Durum.Parsel.Numara, x.Uyari.Mesaj,
                x.Durum.Parsel.Id, x.Uyari.Seviye))
            .ToList();

        var kritikler = _durumlar.SelectMany(d => d.Uyarilar).Where(u => u.Seviye == UyariSeviyesi.Kritik).ToList();
        if (balonGoster) YeniKritikleriBildir(kritikler);
        _bilinenKritikler = kritikler.Select(u => (u.ParselNumara, u.Tur)).ToHashSet();

        DetayiGoster();
        OzetiYaz();
    }

    private void ParselSec(int? parselId)
    {
        _seciliParselId = parselId;
        foreach (var gorunum in _gorunumler) gorunum.SeciliParselId = parselId;
        DetayiGoster();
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
        var durum = _durumlar.FirstOrDefault(d => d.Parsel.Id == _seciliParselId);
        if (durum == null)
        {
            _parselBasligi.Text = "Parsel seçilmedi";
            _parselOzeti.Text = "Ayrıntıları görmek için haritada bir parsele tıklayın.";
            _detayTablosu.DataSource = null;
            return;
        }

        var olcum = durum.Olcum;
        _parselBasligi.Text = $"<size=+7><b>Parsel {durum.Parsel.Numara}</b></size>      " +
                              $"<size=+11><b><color={Gosterim.Hex(Gosterim.PuanRengi(durum.VerimPuani))}>{durum.VerimPuani}</color></b></size>" +
                              "<color=gray> / 100 verim puanı</color>";
        _parselOzeti.Text = $"{durum.Parsel.AgacSayisi} zeytin ağacı   ·   Son ölçüm {olcum.Zaman:dd.MM.yyyy HH:mm:ss}\n" +
                            (durum.Uyarilar.Count == 0 ? "Tüm değerler ideal aralıkta." : $"Sorunlu: {Gosterim.Eksikler(durum)}");

        _detayTablosu.DataSource = _araliklar.Select(a =>
        {
            double deger = olcum.DegerAl(a.Tur);
            var uyari = durum.Uyarilar.FirstOrDefault(u => u.Tur == a.Tur);
            string durumYazisi = uyari == null ? "İdeal"
                : $"{(deger < a.Min ? "Düşük" : "Yüksek")} ({Gosterim.Seviye(uyari.Seviye).ToLower()})";
            return new DetaySatiri(Gosterim.Baslik(a.Tur), $"{deger:0.##} {a.Birim}".Trim(),
                $"{a.Min:0.##} - {a.Max:0.##} {a.Birim}".Trim(), (deger - a.Min) / a.Genislik, durumYazisi, uyari?.Seviye);
        }).ToList();
    }

    private void OzetiYaz()
    {
        if (_durumlar.Count == 0) return;
        int ortalama = (int)Math.Round(_durumlar.Average(d => d.VerimPuani));
        int sorunlu = _durumlar.Count(d => d.Uyarilar.Count > 0);
        int kritik = _durumlar.Sum(d => d.Uyarilar.Count(u => u.Seviye == UyariSeviyesi.Kritik));
        var sonOlcum = _durumlar.Max(d => d.Olcum.Zaman);

        _verimKarti.Ayarla($"{ortalama} / 100", $"En düşük parsel: {_durumlar.Min(d => d.VerimPuani)}", Gosterim.PuanRengi(ortalama));
        _sorunKarti.Ayarla($"{sorunlu} / {_durumlar.Count}", "Uyarısı olan parsel sayısı",
            sorunlu == 0 ? Gosterim.Iyi : sorunlu <= 6 ? Gosterim.Orta : Gosterim.Kotu);
        _kritikKarti.Ayarla(kritik.ToString(), kritik == 0 ? "Acil müdahale gerekmiyor" : "Acil müdahale bekliyor",
            kritik == 0 ? Gosterim.Iyi : Gosterim.Kotu);
        _havaKarti.Ayarla(Gosterim.Hava(_servis.Hava), $"Son ölçüm {sonOlcum:HH:mm:ss}",
            _servis.Hava switch { HavaDurumu.Yagmur => Color.FromArgb(30, 136, 229), HavaDurumu.Kuraklik => Color.FromArgb(239, 108, 0), _ => Gosterim.Notr });

        _durumYazisi.Caption = $"Son ölçüm: {sonOlcum:HH:mm:ss}    Otomatik ölçüm: {(_otomatikOlcum.Checked ? "açık" : "kapalı")}";
    }

    // ---------- Tablo görünümü ----------

    private void SutunlariAyarla()
    {
        // Otomatik genişlikte oranlar korunur.
        if (_bildirimGorunumu.Columns.Count == 0) _bildirimGorunumu.PopulateColumns();
        _bildirimGorunumu.Columns[nameof(BildirimSatiri.Seviye)].Width = 90;
        _bildirimGorunumu.Columns[nameof(BildirimSatiri.Parsel)].Width = 75;
        _bildirimGorunumu.Columns[nameof(BildirimSatiri.Mesaj)].Width = 800;
        _bildirimGorunumu.Columns[nameof(BildirimSatiri.Parsel)].AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
    }

    private static GridView TabloKur(GridControl tablo)
    {
        var gorunum = new GridView(tablo);
        tablo.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        gorunum.RowHeight = 28;
        return gorunum;
    }

    /// <summary>Hücreye renkli nokta ve metin çizer.</summary>
    private static void SeviyeCiz(RowCellCustomDrawEventArgs e, Color renk, string metin)
    {
        e.Appearance.DrawBackground(e.Cache, e.Bounds);
        int cap = 10, y = e.Bounds.Y + (e.Bounds.Height - cap) / 2;
        e.Cache.FillEllipse(e.Bounds.X + 8, y, cap, cap, renk);
        var yaziAlani = Rectangle.FromLTRB(e.Bounds.X + 8 + cap + 8, e.Bounds.Y, e.Bounds.Right, e.Bounds.Bottom);
        e.Appearance.DrawString(e.Cache, metin, yaziAlani);
        e.Handled = true;
    }

    /// <summary>Değerin ideal aralığa göre konumunu yatay ölçekte gösterir (yeşil bant = ideal aralık).</summary>
    private static void OlcekCiz(RowCellCustomDrawEventArgs e, DetaySatiri satir)
    {
        e.Appearance.DrawBackground(e.Cache, e.Bounds);
        var cubuk = Rectangle.Inflate(e.Bounds, -10, -(e.Bounds.Height / 2 - 3));
        if (cubuk.Width < 20) { e.Handled = true; return; }

        // Ölçek -0.5 ile 1.5 arası: ideal aralık ortadaki yarı.
        int X(double konum) => cubuk.X + (int)Math.Round((Math.Clamp(konum, -0.5, 1.5) + 0.5) / 2 * cubuk.Width);
        e.Cache.FillRectangle(Color.FromArgb(226, 230, 234), cubuk);
        e.Cache.FillRectangle(Color.FromArgb(150, Gosterim.Iyi), Rectangle.FromLTRB(X(0), cubuk.Y, X(1), cubuk.Bottom));

        int cap = 12, x = X(satir.Konum) - cap / 2, y = cubuk.Y + cubuk.Height / 2 - cap / 2;
        e.Cache.FillEllipse(x - 1, y - 1, cap + 2, cap + 2, Color.White);
        e.Cache.FillEllipse(x, y, cap, cap, Gosterim.SeviyeRengi(satir.Seviye));
        e.Handled = true;
    }
}
