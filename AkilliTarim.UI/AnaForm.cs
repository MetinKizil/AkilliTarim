using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.UI.Formlar;
using AkilliTarim.UI.Kontroller;
using AkilliTarim.UI.Raporlama;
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
    private readonly GridControl _gecmisTablosu = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gozlemTablosu = new() { Dock = DockStyle.Fill };
    private readonly GridView _detayGorunumu;
    private readonly GridView _bildirimGorunumu;
    private readonly GridView _gecmisGorunumu;
    private readonly GridView _gozlemGorunumu;
    private readonly PanelControl _islemDugmeleri = new();
    private readonly ParselGrafigi _grafik = new() { Dock = DockStyle.Fill };
    private readonly AlertControl _balon = new();
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = OlcumAraligiMs };

    private List<ParselDurumu> _durumlar = [];
    private List<ParametreAraligi> _araliklar = [];
    private HashSet<(int Parsel, OlcumTuru Tur)> _bilinenKritikler = [];
    private int? _seciliParselId;

    // Toplu işlem modu: haritada işaretlenen parsellere tek komutla sulama/takviye
    private readonly PanelControl _topluCubuk = new();
    private readonly LabelControl _topluYazi = new() { AllowHtmlString = true };
    private readonly ComboBoxEdit _topluTur = new();
    private readonly SimpleButton _topluUygula = new();
    private OlcumTuru? _topluIslem;
    private Dictionary<int, Mudahale> _topluOneriler = [];
    private HashSet<int> _topluSecili = [];

    public AnaForm(TarlaServisi servis)
    {
        _servis = servis;
        _gorunumler = [_harita2B, _harita3B];
        _detayGorunumu = TabloKur(_detayTablosu);
        _bildirimGorunumu = TabloKur(_bildirimTablosu);
        _gecmisGorunumu = TabloKur(_gecmisTablosu);
        _gozlemGorunumu = TabloKur(_gozlemTablosu);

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

        var araliklar = new BarButtonItem { Caption = "İdeal aralıklar", RibbonStyle = RibbonItemStyles.SmallWithText };
        araliklar.ImageOptions.SvgImage = Simgeler.Disli;
        araliklar.ItemClick += (_, _) => PencereAc(() => new AraliklarFormu(_servis));
        var topluSulama = new BarButtonItem { Caption = "Toplu sulama", RibbonStyle = RibbonItemStyles.SmallWithText };
        topluSulama.ImageOptions.SvgImage = Simgeler.Damla;
        topluSulama.ItemClick += (_, _) => TopluBaslat(OlcumTuru.Nem);
        var topluTakviye = new BarButtonItem { Caption = "Toplu takviye", RibbonStyle = RibbonItemStyles.SmallWithText };
        topluTakviye.ImageOptions.SvgImage = Simgeler.Filiz;
        topluTakviye.ItemClick += (_, _) => TopluBaslat(EnCokIhtiyacOlanMineral());
        var topluGrubu = new RibbonPageGroup("Toplu işlem") { AllowTextClipping = false };
        topluGrubu.ItemLinks.Add(topluSulama);
        topluGrubu.ItemLinks.Add(topluTakviye);

        var analiz = new BarButtonItem { Caption = "Tarlayı analiz et", RibbonStyle = RibbonItemStyles.SmallWithText };
        analiz.ImageOptions.SvgImage = Simgeler.Yildiz;
        analiz.ItemClick += (_, _) => AnalizAc();
        var yapayZekaGrubu = new RibbonPageGroup("Yapay zekâ") { AllowTextClipping = false };
        yapayZekaGrubu.ItemLinks.Add(analiz);

        var pdf = new BarButtonItem { Caption = "PDF raporu", RibbonStyle = RibbonItemStyles.SmallWithText };
        pdf.ImageOptions.SvgImage = Simgeler.Pdf;
        pdf.ItemClick += (_, _) => RaporKaydet(pdfMi: true);
        var excel = new BarButtonItem { Caption = "Excel raporu", RibbonStyle = RibbonItemStyles.SmallWithText };
        excel.ImageOptions.SvgImage = Simgeler.Excel;
        excel.ItemClick += (_, _) => RaporKaydet(pdfMi: false);
        var raporGrubu = new RibbonPageGroup("Rapor") { AllowTextClipping = false };
        raporGrubu.ItemLinks.Add(pdf);
        raporGrubu.ItemLinks.Add(excel);

        var ayarGrubu = new RibbonPageGroup("Ayarlar") { AllowTextClipping = false };
        ayarGrubu.ItemLinks.Add(araliklar);

        _serit.Items.AddRange([simdiOlc, _otomatikOlcum, sifirla, topluSulama, topluTakviye, analiz, pdf, excel, araliklar, _durumYazisi]);
        var sayfa = new RibbonPage("Tarla");
        sayfa.Groups.AddRange([sensorGrubu, topluGrubu, yapayZekaGrubu, raporGrubu, havaGrubu, gorunumGrubu, ayarGrubu]);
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
        _islemDugmeleri.Dock = DockStyle.Top;
        _islemDugmeleri.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _islemDugmeleri.Padding = new Padding(12, 0, 12, 8);
        DugmeEkle(_islemDugmeleri, "Parseli düzenle", Simgeler.Kalem, 140, ParseliDuzenle);
        DugmeEkle(_islemDugmeleri, "Takviye yap", Simgeler.Filiz, 125, () => MudahaleAc(OnerilenMineral()));
        DugmeEkle(_islemDugmeleri, "Sula", Simgeler.Damla, 90, () => MudahaleAc(OlcumTuru.Nem));

        var detaySekmeleri = new XtraTabControl { Dock = DockStyle.Fill };
        detaySekmeleri.TabPages.AddRange([
            Sekme("Ölçümler", _detayTablosu, null),
            Sekme("Grafik", _grafik, null),
            Sekme("İşlem geçmişi", _gecmisTablosu, alt => DugmeEkle(alt, "Seçili kaydı sil", Simgeler.Sil, 150, GecmisKaydiniSil)),
            Sekme("Saha gözlemleri", _gozlemTablosu, alt =>
            {
                DugmeEkle(alt, "Sil", Simgeler.Sil, 80, GozlemiSil);
                DugmeEkle(alt, "Düzenle", Simgeler.Kalem, 100, GozlemiDuzenle);
                DugmeEkle(alt, "Yeni gözlem", Simgeler.Ekle, 125, GozlemEkle);
            })
        ]);

        var detayKutusu = new GroupControl { Text = "Parsel detayı", Dock = DockStyle.Fill };
        detayKutusu.Controls.Add(detaySekmeleri);
        detayKutusu.Controls.Add(_islemDugmeleri);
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
        anaBolum.Panel1.Controls.Add(TopluCubukKur());
        anaBolum.Panel2.Controls.Add(sagSutun);

        Controls.Add(anaBolum);
        Controls.Add(kartlar);
        Load += (_, _) =>
        {
            kartlar.Height = LogicalToDeviceUnits(100);
            anaBolum.SplitterPosition = LogicalToDeviceUnits(620);
            sagSutun.SplitterPosition = LogicalToDeviceUnits(175); // bildirim yüksekliği
            _islemDugmeleri.Height = LogicalToDeviceUnits(40);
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
        _bildirimGorunumu.DoubleClick += (_, _) =>
        {
            if (_bildirimGorunumu.GetFocusedRow() is BildirimSatiri satir) MudahaleAc(satir.Tur);
        };
        _detayGorunumu.DoubleClick += (_, _) =>
        {
            if (_detayGorunumu.GetFocusedRow() is DetaySatiri satir) MudahaleAc(satir.Tur);
        };
        _gozlemGorunumu.DoubleClick += (_, _) => GozlemiDuzenle();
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
                x.Durum.Parsel.Id, x.Uyari.Seviye, x.Uyari.Tur))
            .ToList();

        var kritikler = _durumlar.SelectMany(d => d.Uyarilar).Where(u => u.Seviye == UyariSeviyesi.Kritik).ToList();
        if (balonGoster) YeniKritikleriBildir(kritikler);
        _bilinenKritikler = kritikler.Select(u => (u.ParselNumara, u.Tur)).ToHashSet();

        DetayiGoster();
        OzetiYaz();
        if (_topluIslem is { } topluTur) TopluBaslat(topluTur, secimiKoru: true);
    }

    private void ParselSec(int? parselId)
    {
        if (_topluIslem != null && parselId is { } id) TopluSecimDegistir(id);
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
            _detayTablosu.DataSource = _gecmisTablosu.DataSource = _gozlemTablosu.DataSource = null;
            _islemDugmeleri.Enabled = false;
            return;
        }
        _islemDugmeleri.Enabled = true;
        ListeleriGoster(durum.Parsel.Id);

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
                $"{a.Min:0.##} - {a.Max:0.##} {a.Birim}".Trim(), (deger - a.Min) / a.Genislik, durumYazisi, uyari?.Seviye, a.Tur);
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

    // ---------- Yapay zekâ ve rapor ----------

    private const int AnalizGecerlilikDakika = 15;
    private (Core.YapayZeka.AnalizSonucu Sonuc, DateTime Zaman)? _sonAnaliz;

    /// <summary>Analiz penceresini açar; başarılı sonuç PDF raporunda kullanılmak üzere saklanır.</summary>
    private Core.YapayZeka.AnalizSonucu? AnalizAc()
    {
        using var pencere = new AnalizFormu(_servis);
        pencere.ShowDialog(this);
        if (pencere.Sonuc is { } sonuc) _sonAnaliz = (sonuc, DateTime.Now);
        return pencere.Sonuc;
    }

    /// <summary>PDF'e eklenecek analiz: yakın zamanda yapıldıysa onu kullanır, değilse kullanıcıya sorup yenisini yapar.</summary>
    private Core.YapayZeka.AnalizSonucu? RaporIcinAnaliz()
    {
        if (_sonAnaliz is { } son && DateTime.Now - son.Zaman < TimeSpan.FromMinutes(AnalizGecerlilikDakika))
            return son.Sonuc;

        var cevap = XtraMessageBox.Show(this,
            "Rapora yapay zekâ değerlendirmesi de eklensin mi?\nEvet derseniz önce tarla analiz edilir, sonuç raporun sonuna eklenir.",
            "PDF raporu", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (cevap == DialogResult.Cancel) throw new OperationCanceledException();
        return cevap == DialogResult.Yes ? AnalizAc() : null;
    }

    private void RaporKaydet(bool pdfMi)
    {
        Core.YapayZeka.AnalizSonucu? analiz = null;
        if (pdfMi)
        {
            try { analiz = RaporIcinAnaliz(); }
            catch (OperationCanceledException) { return; }
        }

        using var kaydet = new XtraSaveFileDialog
        {
            Filter = pdfMi ? "PDF dosyası (*.pdf)|*.pdf" : "Excel dosyası (*.xlsx)|*.xlsx",
            FileName = $"Tarla raporu {DateTime.Now:yyyy-MM-dd HH-mm}",
            Title = pdfMi ? "PDF raporunu kaydet" : "Excel raporunu kaydet"
        };
        if (kaydet.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            if (pdfMi) TarlaRaporu.PdfOlustur(kaydet.FileName, _durumlar, Gosterim.Hava(_servis.Hava), analiz);
            else TarlaRaporu.ExcelOlustur(kaydet.FileName, _durumlar);
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, $"Rapor oluşturulamadı: {hata.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (XtraMessageBox.Show(this, $"Rapor kaydedildi:\n{kaydet.FileName}\n\nŞimdi açılsın mı?", "Rapor",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(kaydet.FileName) { UseShellExecute = true });
    }

    // ---------- Toplu sulama / takviye ----------

    private PanelControl TopluCubukKur()
    {
        _topluCubuk.Dock = DockStyle.Top;
        _topluCubuk.Visible = false;
        _topluCubuk.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _topluCubuk.Appearance.BackColor = Color.FromArgb(227, 240, 252);
        _topluCubuk.Appearance.Options.UseBackColor = true;
        _topluCubuk.Padding = new Padding(10, 8, 10, 8);

        _topluTur.Dock = DockStyle.Left;
        _topluTur.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _topluTur.SelectedIndexChanged += (_, _) =>
        {
            if (_topluTur.SelectedItem is TopluSecenek secenek && secenek.Tur != _topluIslem) TopluBaslat(secenek.Tur);
        };

        _topluYazi.Dock = DockStyle.Fill;
        _topluYazi.Padding = new Padding(12, 0, 8, 0);
        _topluYazi.AutoSizeMode = LabelAutoSizeMode.None;
        _topluYazi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _topluYazi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        var vazgec = new SimpleButton { Text = "Vazgeç", Dock = DockStyle.Right };
        vazgec.Click += (_, _) => TopluBitir();
        _topluUygula.Dock = DockStyle.Right;
        _topluUygula.ImageOptions.SvgImageSize = new Size(16, 16);
        _topluUygula.Appearance.Font = new Font(_topluUygula.Appearance.Font, FontStyle.Bold);
        _topluUygula.Click += (_, _) => TopluUygula();

        _topluCubuk.Controls.Add(_topluYazi);
        _topluCubuk.Controls.Add(_topluTur);
        _topluCubuk.Controls.Add(_topluUygula);
        _topluCubuk.Controls.Add(new PanelControl { Dock = DockStyle.Right, Width = 6, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, BackColor = Color.Transparent });
        _topluCubuk.Controls.Add(vazgec);
        Load += (_, _) =>
        {
            _topluCubuk.Height = LogicalToDeviceUnits(52);
            _topluTur.Width = LogicalToDeviceUnits(230);
            _topluUygula.Width = LogicalToDeviceUnits(150);
            vazgec.Width = LogicalToDeviceUnits(90);
        };
        return _topluCubuk;
    }

    private record TopluSecenek(OlcumTuru Tur, string Ad)
    {
        public override string ToString() => Ad;
    }

    private static string TopluAd(OlcumTuru tur) => tur == OlcumTuru.Nem ? "Sulama" : $"{Gosterim.Baslik(tur)} takviyesi";

    private OlcumTuru EnCokIhtiyacOlanMineral() =>
        Enum.GetValues<OlcumTuru>()
            .Where(t => t is not (OlcumTuru.Nem or OlcumTuru.PH))
            .OrderByDescending(t => _servis.TopluOneriler(t).Count)
            .First();

    /// <summary>
    /// Toplu işlem modunu açar: bu işleme ihtiyacı olan tüm parseller önerilen miktarla haritada işaretlenir.
    /// secimiKoru: yeni ölçümden sonra kullanıcının kaldırdığı işaretler geri gelmesin.
    /// </summary>
    private void TopluBaslat(OlcumTuru tur, bool secimiKoru = false)
    {
        var oncekiOneriler = _topluOneriler;
        _topluOneriler = _servis.TopluOneriler(tur).ToDictionary(m => m.ParselId);
        _topluSecili = secimiKoru && tur == _topluIslem
            ? _topluOneriler.Keys.Where(id => _topluSecili.Contains(id) || !oncekiOneriler.ContainsKey(id)).ToHashSet()
            : _topluOneriler.Keys.ToHashSet();
        _topluIslem = tur;

        _topluTur.Properties.Items.BeginUpdate();
        _topluTur.Properties.Items.Clear();
        foreach (var secenek in Enum.GetValues<OlcumTuru>().Where(t => t != OlcumTuru.PH))
            _topluTur.Properties.Items.Add(new TopluSecenek(secenek, $"{TopluAd(secenek)}  ({_servis.TopluOneriler(secenek).Count} parsel)"));
        _topluTur.Properties.Items.EndUpdate();
        _topluTur.SelectedItem = _topluTur.Properties.Items.Cast<TopluSecenek>().First(s => s.Tur == tur);

        _topluUygula.Text = tur == OlcumTuru.Nem ? "Sula" : "Takviye uygula";
        _topluUygula.ImageOptions.SvgImage = tur == OlcumTuru.Nem ? Simgeler.Damla : Simgeler.Filiz;
        _topluCubuk.Visible = true;
        TopluGoster();
    }

    private void TopluSecimDegistir(int parselId)
    {
        if (!_topluOneriler.ContainsKey(parselId)) return;
        if (!_topluSecili.Remove(parselId)) _topluSecili.Add(parselId);
        TopluGoster();
    }

    private void TopluGoster()
    {
        var secilenler = _topluSecili.Select(id => _topluOneriler[id]).ToList();
        var isaretler = secilenler.ToDictionary(m => m.ParselId, m => $"{m.Miktar:n0} {(m.Birim == "litre" ? "L" : "g")}");
        foreach (var gorunum in _gorunumler) gorunum.Isaretle(isaretler);

        string ad = TopluAd(_topluIslem!.Value);
        if (_topluOneriler.Count == 0)
        {
            _topluYazi.Text = $"<b>{ad}</b> gereken parsel yok. Tüm parseller ideal alt sınırın üzerinde.";
            _topluUygula.Enabled = false;
            return;
        }
        string birim = _topluOneriler.Values.First().Birim;
        _topluYazi.Text = $"<b>{secilenler.Count} / {_topluOneriler.Count} parsel</b> işaretli, toplam <b>{secilenler.Sum(m => m.Miktar):n0} {birim}</b>. " +
                          "<color=gray>Parsele tıklayarak işareti kaldırın / ekleyin.</color>";
        _topluUygula.Enabled = secilenler.Count > 0;
    }

    private void TopluUygula()
    {
        var secilenler = _topluSecili.Select(id => _topluOneriler[id]).ToList();
        if (secilenler.Count == 0) return;
        string birim = secilenler[0].Birim;
        string soru = $"{secilenler.Count} parsele toplam {secilenler.Sum(m => m.Miktar):n0} {birim} uygulanacak " +
                      $"({TopluAd(_topluIslem!.Value).ToLower()}). Onaylıyor musunuz?";
        if (XtraMessageBox.Show(this, soru, "Toplu işlem", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            int sayi = _servis.TopluUygula(secilenler);
            TopluBitir();
            Yenile(balonGoster: false);
            _durumYazisi.Caption = $"{sayi} parsele {TopluAd(secilenler[0].HedefTur).ToLower()} uygulandı ({DateTime.Now:HH:mm}).";
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, $"Toplu işlem yapılamadı: {hata.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void TopluBitir()
    {
        _topluIslem = null;
        _topluOneriler = [];
        _topluSecili = [];
        _topluCubuk.Visible = false;
        foreach (var gorunum in _gorunumler) gorunum.Isaretle(null);
    }

    // ---------- Sulama, takviye, gözlem ve ayar işlemleri ----------

    private ParselDurumu? SeciliDurum => _durumlar.FirstOrDefault(d => d.Parsel.Id == _seciliParselId);

    private void ListeleriGoster(int parselId)
    {
        _grafik.Goster(_servis, parselId, _araliklar);
        _gecmisTablosu.DataSource = _servis.Mudahaleler(parselId)
            .Select(m => new GecmisSatiri(m.Zaman, m.Aciklama, $"{m.Miktar:0.#} {m.Birim}", m.Id)).ToList();
        _gozlemTablosu.DataSource = _servis.Gozlemler(parselId)
            .Select(g => new GozlemSatiri(g.Tarih, g.Aciklama, g)).ToList();
    }

    /// <summary>Parselde eksik olan ilk minerali, yoksa azotu döner.</summary>
    private OlcumTuru OnerilenMineral() =>
        SeciliDurum?.Uyarilar.Select(u => u.Tur).FirstOrDefault(t => t is not (OlcumTuru.Nem or OlcumTuru.PH)) is { } tur and not OlcumTuru.Nem
            ? tur
            : OlcumTuru.Azot;

    private void MudahaleAc(OlcumTuru tur)
    {
        if (SeciliDurum is not { } durum) return;
        if (tur == OlcumTuru.PH)
        {
            XtraMessageBox.Show(this, "pH düzeltmesi (kireç veya kükürt) bu sürümde uzaktan yapılamıyor. Saha gözlemi olarak not edebilirsiniz.",
                "pH", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        PencereAc(() => new MudahaleFormu(_servis, durum, _araliklar, tur));
    }


    private void ParseliDuzenle()
    {
        if (SeciliDurum is { } durum) PencereAc(() => new ParselFormu(_servis, durum.Parsel));
    }

    private void GozlemEkle()
    {
        if (SeciliDurum is { } durum)
            PencereAc(() => new GozlemFormu(_servis, new Gozlem { ParselId = durum.Parsel.Id }, durum.Parsel.Numara));
    }

    private void GozlemiDuzenle()
    {
        if (SeciliDurum is { } durum && _gozlemGorunumu.GetFocusedRow() is GozlemSatiri satir)
            PencereAc(() => new GozlemFormu(_servis, satir.Kaynak, durum.Parsel.Numara));
    }

    private void GozlemiSil()
    {
        if (_gozlemGorunumu.GetFocusedRow() is not GozlemSatiri satir) return;
        if (Onayla($"\"{satir.Aciklama}\" gözlemi silinecek. Emin misiniz?"))
            Calistir(() => _servis.GozlemSil(satir.Kaynak.Id));
    }

    private void GecmisKaydiniSil()
    {
        if (_gecmisGorunumu.GetFocusedRow() is not GecmisSatiri satir) return;
        if (Onayla($"{satir.Tarih:dd.MM.yyyy HH:mm} tarihli \"{satir.Islem}\" kaydı geçmişten silinecek.\n" +
                   "Not: İşlemin tarladaki etkisi geri alınmaz. Emin misiniz?"))
            Calistir(() => _servis.MudahaleSil(satir.Id));
    }

    private bool Onayla(string mesaj) =>
        XtraMessageBox.Show(this, mesaj, "Silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>Düzenleme penceresini açar; kaydedilirse ekranı yeniler.</summary>
    private void PencereAc(Func<DuzenlemeFormu> olustur)
    {
        try
        {
            using var pencere = olustur();
            if (pencere.ShowDialog(this) == DialogResult.OK) Yenile(balonGoster: false);
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, $"Pencere açılamadı: {hata.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Calistir(Action islem)
    {
        try
        {
            islem();
            Yenile(balonGoster: false);
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(this, $"İşlem yapılamadı: {hata.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private XtraTabPage Sekme(string baslik, Control tablo, Action<PanelControl>? altDugmeler)
    {
        var sayfa = new XtraTabPage { Text = baslik };
        sayfa.Controls.Add(tablo);
        if (altDugmeler != null)
        {
            var alt = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = LogicalToDeviceUnits(42),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                Padding = new Padding(6)
            };
            altDugmeler(alt);
            sayfa.Controls.Add(alt);
        }
        return sayfa;
    }

    /// <summary>Panele sağdan sola dizilen simgeli düğme ekler.</summary>
    private void DugmeEkle(PanelControl panel, string yazi, DevExpress.Utils.Svg.SvgImage simge, int genislik, Action tiklandi)
    {
        var dugme = new SimpleButton { Text = yazi, Dock = DockStyle.Left, Width = LogicalToDeviceUnits(genislik) };
        dugme.ImageOptions.SvgImage = simge;
        dugme.ImageOptions.SvgImageSize = new Size(16, 16);
        dugme.Click += (_, _) => tiklandi();
        panel.Controls.Add(new PanelControl { Dock = DockStyle.Left, Width = LogicalToDeviceUnits(6), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder });
        panel.Controls.Add(dugme);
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
        gorunum.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is DateTime tarih) e.DisplayText = tarih.ToString("dd.MM.yyyy HH:mm");
        };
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
