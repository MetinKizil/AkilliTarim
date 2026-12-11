using System.Diagnostics;
using System.IO;
using AkilliTarim.Core.YapayZeka;
using AkilliTarim.UI.Kontroller;
using AkilliTarim.UI.Raporlama;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>
/// Raporlar: PDF ve Excel raporu oluşturma, daha önce kaydedilen raporları listeleme ve açma.
/// Raporlar Belgeler altındaki sabit bir klasöre kaydedilir; kullanıcı dosya yolu aramak zorunda kalmaz.
/// </summary>
public class RaporlarSayfasi : Sayfa
{
    public static readonly string Klasor = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Akıllı Zeytin Tarlası Raporları");

    private readonly CheckEdit _analizEkle = new() { Text = "Danışman değerlendirmesini ekle", Checked = true };
    private readonly LabelControl _durum = Tasarim.Aciklama();
    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly List<SimpleButton> _olusturmaDugmeleri = [];

    public RaporlarSayfasi(TarlaOturumu oturum)
        : base(oturum, "Raporlar", $"Raporlar Belgeler klasöründeki \"{Path.GetFileName(Klasor)}\" klasörüne kaydedilir.")
    {
        _gorunum = Tasarim.TabloKur(_tablo, "Henüz rapor oluşturulmadı. Yukarıdan bir rapor oluşturun.");
        _gorunum.DoubleClick += (_, _) => Ac();
        _analizEkle.Properties.Appearance.Font = new Font(Tasarim.Yazi, 9.75f);
        _analizEkle.BackColor = Color.Transparent;
        _analizEkle.Properties.AutoWidth = true;

        var pdf = SecenekKarti(Simgeler.Pdf, "Tarla raporu (PDF)",
            "Tüm parsellerin verim puanı, ölçümleri ve sorunları. Danışmanın değerlendirmesi raporun sonuna eklenir.",
            "PDF oluştur", () => Olustur(pdfMi: true), _analizEkle);
        var excel = SecenekKarti(Simgeler.Excel, "Ölçüm tablosu (Excel)",
            "Tüm parsellerin son ölçümleri ve sorunları; kendi hesaplarınız için düzenlenebilir tablo.",
            "Excel oluştur", () => Olustur(pdfMi: false), null);

        var secenekler = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        secenekler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        secenekler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Tasarim.P(16)));
        secenekler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        secenekler.Controls.Add(pdf, 0, 0);
        secenekler.Controls.Add(excel, 2, 0);
        secenekler.Height = Tasarim.P(150);

        var dugmeler = Tasarim.DugmeSiras(false,
            Tasarim.Dugme("Aç", Simgeler.MenuRapor, Ac),
            Tasarim.Dugme("Klasörü aç", Simgeler.Klasor, KlasoruAc));
        dugmeler.Dock = DockStyle.Bottom;
        dugmeler.Padding = Tasarim.P(0, 12, 0, 0);
        Icerik.Controls.Add(_tablo);
        Icerik.Controls.Add(dugmeler);
        Tasarim.Diz(Icerik, null, Tasarim.BolumBasligi("Yeni rapor"), Tasarim.Bosluk(10), secenekler, Tasarim.Bosluk(6), _durum,
            Tasarim.Bosluk(Tasarim.BolumArasi), Tasarim.BolumBasligi("Kaydedilen raporlar"), Tasarim.Bosluk(10));

        Oturum.AnalizDegisti += AnalizDurumunuYaz;
        AnalizDurumunuYaz();
    }

    public override void Acildi() => Listele();

    private Kart SecenekKarti(SvgImage simge, string baslik, string aciklama, string dugmeYazisi, Action tiklandi, Control? ek)
    {
        var kart = new Kart { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = Tasarim.P(16, 14, 16, 14) };
        var ust = Tasarim.Etiket(baslik, 11f, kalin: true);
        ust.ImageOptions.SvgImage = simge;
        ust.ImageOptions.SvgImageSize = new Size(Tasarim.P(20), Tasarim.P(20));
        ust.ImageAlignToText = ImageAlignToText.LeftCenter;
        var alt = Tasarim.Aciklama(aciklama);
        alt.Padding = Tasarim.P(0, 6, 0, 0);
        var dugme = Tasarim.Dugme(dugmeYazisi, null, tiklandi, birincil: ek != null);
        _olusturmaDugmeleri.Add(dugme);
        var sira = ek == null ? Tasarim.DugmeSiras(false, dugme) : Tasarim.DugmeSiras(false, dugme, ek);
        sira.Dock = DockStyle.Bottom;
        if (ek != null) ek.Margin = Tasarim.P(Tasarim.OgeArasi, 4, 0, 0);
        foreach (Control c in new Control[] { ust, alt }) c.BackColor = Color.Transparent;
        kart.Controls.Add(alt);
        kart.Controls.Add(ust);
        kart.Controls.Add(sira);
        return kart;
    }

    private void AnalizDurumunuYaz()
    {
        if (Oturum.AnalizSuruyor) { _durum.Text = "Danışman tarlayı inceliyor..."; return; }
        _durum.Text = Oturum.AnalizGuncel
            ? $"PDF'e {Oturum.SonAnalizZamani:HH:mm} tarihli danışman değerlendirmesi eklenecek."
            : "Güncel bir danışman değerlendirmesi yok; PDF oluşturulurken danışmana yeniden sorulur.";
    }

    private async void Olustur(bool pdfMi)
    {
        foreach (var d in _olusturmaDugmeleri) d.Enabled = false;
        try
        {
            AnalizSonucu? analiz = null;
            if (pdfMi && _analizEkle.Checked)
            {
                try
                {
                    analiz = Oturum.AnalizGuncel ? Oturum.SonAnaliz : await Oturum.AnalizEtAsync();
                }
                catch (Exception hata) when (hata is not OperationCanceledException)
                {
                    if (!Onayla($"Danışman değerlendirmesi alınamadı: {hata.Message}\nRapor değerlendirme olmadan oluşturulsun mu?", "PDF raporu"))
                        return;
                }
            }

            Directory.CreateDirectory(Klasor);
            string dosya = Path.Combine(Klasor, $"Tarla raporu {DateTime.Now:yyyy-MM-dd HH-mm-ss}.{(pdfMi ? "pdf" : "xlsx")}");
            if (pdfMi) TarlaRaporu.PdfOlustur(dosya, Oturum.Durumlar, Gosterim.Hava(Oturum.Servis.Hava), analiz);
            else TarlaRaporu.ExcelOlustur(dosya, Oturum.Durumlar);

            Listele(odaklanacak: dosya);
            _durum.Text = $"Kaydedildi: <b>{Path.GetFileName(dosya)}</b>. Açmak için listede çift tıklayın.";
            Oturum.Bildir($"{(pdfMi ? "PDF" : "Excel")} raporu kaydedildi.");
        }
        catch (OperationCanceledException) { }
        catch (Exception hata)
        {
            Hata($"Rapor oluşturulamadı: {hata.Message}");
        }
        finally
        {
            foreach (var d in _olusturmaDugmeleri) d.Enabled = true;
        }
    }

    private void Listele(string? odaklanacak = null)
    {
        var satirlar = !Directory.Exists(Klasor) ? [] : new DirectoryInfo(Klasor).GetFiles()
            .Where(f => f.Extension is ".pdf" or ".xlsx")
            .OrderByDescending(f => f.CreationTime)
            .Select(f => new RaporSatiri(Path.GetFileNameWithoutExtension(f.Name), f.Extension == ".pdf" ? "PDF" : "Excel",
                f.CreationTime, $"{Math.Max(1, f.Length / 1024):n0} KB", f.FullName))
            .ToList();
        _tablo.DataSource = satirlar;
        if (odaklanacak != null)
            _gorunum.FocusedRowHandle = _gorunum.GetRowHandle(satirlar.FindIndex(s => s.Yol == odaklanacak));
    }

    private void Ac()
    {
        if (_gorunum.GetFocusedRow() is not RaporSatiri satir) return;
        try { Process.Start(new ProcessStartInfo(satir.Yol) { UseShellExecute = true }); }
        catch (Exception hata) { Hata($"Rapor açılamadı: {hata.Message}"); }
    }

    private void KlasoruAc()
    {
        Directory.CreateDirectory(Klasor);
        Process.Start(new ProcessStartInfo(Klasor) { UseShellExecute = true });
    }
}
