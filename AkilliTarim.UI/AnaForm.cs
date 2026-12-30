using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.UI.Sayfalar;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI;

/// <summary>
/// Ana pencere: solda menü, sağda seçili sayfa, altta durum satırı.
/// Sayfalar ortak durumu <see cref="TarlaOturumu"/> üzerinden paylaşır; ana form yalnızca gezinmeyi,
/// zamanlayıcıyı ve kritik uyarı balonlarını yönetir.
/// </summary>
public class AnaForm : XtraForm
{
    private const int OlcumAraligiMs = 60_000;
    private const int EnFazlaParsel = 8;

    private readonly TarlaOturumu _oturum;
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left };
    private readonly NavigationFrame _cerceve = new() { Dock = DockStyle.Fill };
    private readonly Dictionary<SayfaAdi, (Sayfa Sayfa, NavigationPage Kap, AccordionControlElement Oge)> _sayfalar = [];
    private readonly LabelControl _durumYazisi = Tasarim.Etiket(renk: Tasarim.Ikincil);
    private readonly LabelControl _bildirimYazisi = Tasarim.Etiket(renk: Tasarim.Zeytin);
    private readonly AlertControl _balon = new();
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = OlcumAraligiMs };
    private readonly System.Windows.Forms.Timer _bildirimSilici = new() { Interval = 8000 };
    private HashSet<(int Parsel, OlcumTuru Tur)> _bilinenKritikler = [];

    public AnaForm(TarlaServisi servis)
    {
        _oturum = new TarlaOturumu(servis);
        Text = "Akıllı Zeytin Tarlası";
        Size = new Size(Tasarim.P(1280), Tasarim.P(820));
        MinimumSize = new Size(Tasarim.P(1100), Tasarim.P(680));
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        // Pencere ve görev çubuğu, exe ile aynı simgeyi kullanır.
        using (var simge = typeof(AnaForm).Assembly.GetManifestResourceStream("uygulama.ico"))
            if (simge != null) IconOptions.Icon = new Icon(simge);

        SayfaEkle(SayfaAdi.Bugun, "Bugün", Simgeler.MenuBugun, new BugunSayfasi(_oturum));
        SayfaEkle(SayfaAdi.Tarla, "Tarla (2B / 3B)", Simgeler.MenuTarla, new TarlaSayfasi(_oturum));
        SayfaEkle(SayfaAdi.Islemler, "Sulama ve takviye", Simgeler.MenuSulama, new IslemlerSayfasi(_oturum));
        SayfaEkle(SayfaAdi.Gecmis, "İşlem geçmişi", Simgeler.MenuGecmis, new GecmisSayfasi(_oturum));
        SayfaEkle(SayfaAdi.Notlar, "Saha notları", Simgeler.MenuNot, new NotlarSayfasi(_oturum));
        SayfaEkle(SayfaAdi.Danisman, "Tarım danışmanı", Simgeler.MenuDanisman, new DanismanSayfasi(_oturum));
        SayfaEkle(SayfaAdi.Raporlar, "Raporlar", Simgeler.MenuRapor, new RaporlarSayfasi(_oturum));
        SayfaEkle(SayfaAdi.Ayarlar, "Ayarlar", Simgeler.MenuAyarlar, new AyarlarSayfasi(_oturum));

        EkraniKur();
        OlaylariBagla();

        _oturum.Yenile();
        _bilinenKritikler = Kritikler().Select(u => (u.ParselNumara, u.Tur)).ToHashSet();
        _oturum.ParselSec(_oturum.Durumlar.OrderBy(d => d.VerimPuani).FirstOrDefault()?.Parsel.Id);
        Git(SayfaAdi.Bugun);
        _zamanlayici.Start();
    }

    // ---------- Ekran düzeni ----------

    private void SayfaEkle(SayfaAdi ad, string baslik, SvgImage simge, Sayfa sayfa)
    {
        var kap = new NavigationPage { Caption = baslik };
        kap.Controls.Add(sayfa);
        _cerceve.Pages.Add(kap);

        var oge = new AccordionControlElement(ElementStyle.Item) { Text = baslik, Tag = ad };
        oge.ImageOptions.SvgImage = simge;
        oge.ImageOptions.SvgImageSize = new Size(Tasarim.P(20), Tasarim.P(20));
        _menu.Elements.Add(oge);
        _sayfalar[ad] = (sayfa, kap, oge);
    }

    private void EkraniKur()
    {
        _menu.AllowItemSelection = true;
        _menu.ShowFilterControl = ShowFilterControl.Never;
        _menu.Width = Tasarim.P(230);
        _menu.Appearance.Item.Normal.Font = new Font(Tasarim.Yazi, 10.5f);
        _menu.Appearance.Item.Hovered.Font = new Font(Tasarim.Yazi, 10.5f);
        _menu.Appearance.Item.Pressed.Font = new Font(Tasarim.Yazi + " Semibold", 10.5f);
        _menu.ElementClick += (_, e) =>
        {
            if (e.Element.Tag is SayfaAdi ad) Git(ad);
        };

        _cerceve.AllowTransitionAnimation = DefaultBoolean.False;

        // Alt durum satırı: solda ölçüm bilgisi, sağda son işlemin sonucu
        var durumSatiri = Tasarim.Panel(Tasarim.P(16, 0, 16, 0), Tasarim.YumusakZemin);
        durumSatiri.Dock = DockStyle.Bottom;
        durumSatiri.Height = Tasarim.P(30);
        foreach (var etiket in new[] { _durumYazisi, _bildirimYazisi })
        {
            etiket.AutoSizeMode = LabelAutoSizeMode.Horizontal;
            etiket.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            etiket.Appearance.Font = new Font(Tasarim.Yazi, 9f);
        }
        _durumYazisi.Dock = DockStyle.Left;
        _bildirimYazisi.Dock = DockStyle.Right;
        durumSatiri.Controls.Add(_durumYazisi);
        durumSatiri.Controls.Add(_bildirimYazisi);

        Controls.Add(_cerceve);
        Controls.Add(_menu);
        Controls.Add(durumSatiri);
    }

    private void OlaylariBagla()
    {
        _zamanlayici.Tick += (_, _) => Olc();
        _bildirimSilici.Tick += (_, _) => { _bildirimSilici.Stop(); _bildirimYazisi.Text = ""; };
        _oturum.GitIstendi += Git;
        _oturum.Yenilendi += DurumuYaz;
        _oturum.AyarDegisti += () =>
        {
            _zamanlayici.Enabled = _oturum.OtomatikOlcum;
            DurumuYaz();
        };
        _oturum.OlcumAlindi += YeniKritikleriBildir;
        _oturum.Bildirim += mesaj =>
        {
            _bildirimYazisi.Text = mesaj;
            _bildirimSilici.Stop();
            _bildirimSilici.Start();
        };
        FormClosing += (_, _) =>
        {
            _zamanlayici.Stop();
            _oturum.AnaliziIptalEt();
        };
    }

    private void Git(SayfaAdi ad)
    {
        var (sayfa, kap, oge) = _sayfalar[ad];
        _cerceve.SelectedPage = kap;
        _menu.SelectedElement = oge;
        sayfa.Acildi();
    }

    // ---------- Ölçüm ve bildirimler ----------

    private void Olc()
    {
        try
        {
            _oturum.Olc();
        }
        catch (Exception hata)
        {
            _oturum.OtomatikOlcum = false;
            XtraMessageBox.Show(this, $"Ölçüm alınamadı, otomatik ölçüm durduruldu.\n{hata.Message}", "Ölçüm hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void DurumuYaz()
    {
        _durumYazisi.Text = $"Son ölçüm {_oturum.SonOlcum:HH:mm:ss}   ·   Otomatik ölçüm {(_oturum.OtomatikOlcum ? "açık (her dakika)" : "kapalı")}" +
                            $"   ·   Hava {Gosterim.Hava(_oturum.Servis.Hava).ToLower()}";
        int isSayisi = _oturum.Yapilacaklar.Count;
        _sayfalar[SayfaAdi.Bugun].Oge.Text = isSayisi == 0 ? "Bugün" : $"Bugün  ({isSayisi} iş)";
    }

    private List<Uyari> Kritikler() =>
        _oturum.Durumlar.SelectMany(d => d.Uyarilar).Where(u => u.Seviye == UyariSeviyesi.Kritik).ToList();

    /// <summary>Yeni ölçümde ortaya çıkan kritik uyarıları balonla bildirir (her ölçümde en fazla bir balon).</summary>
    private void YeniKritikleriBildir()
    {
        var kritikler = Kritikler();
        var yeniler = kritikler.Where(u => !_bilinenKritikler.Contains((u.ParselNumara, u.Tur))).ToList();
        _bilinenKritikler = kritikler.Select(u => (u.ParselNumara, u.Tur)).ToHashSet();
        if (yeniler.Count == 0) return;

        foreach (var eski in _balon.AlertFormList.ToList()) eski.Close();
        if (yeniler.Count == 1)
        {
            _balon.Show(this, $"Parsel {yeniler[0].ParselNumara}: kritik uyarı", yeniler[0].Mesaj);
            return;
        }
        var parseller = yeniler.Select(u => u.ParselNumara).Distinct().OrderBy(n => n).ToList();
        string liste = string.Join(", ", parseller.Take(EnFazlaParsel)) + (parseller.Count > EnFazlaParsel ? " ..." : "");
        _balon.Show(this, $"{yeniler.Count} yeni kritik uyarı", $"Parseller: {liste}{Environment.NewLine}Ayrıntılar Bugün sayfasında.");
    }
}
