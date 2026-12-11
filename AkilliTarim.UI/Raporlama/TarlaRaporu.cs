using System.ComponentModel;
using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.YapayZeka;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrintingLinks;

namespace AkilliTarim.UI.Raporlama;

/// <summary>Tarlanın anlık durumunu PDF veya Excel dosyasına aktarır.</summary>
public static class TarlaRaporu
{
    public record Satir(
        [property: DisplayName("Parsel")] int Parsel,
        [property: DisplayName("Verim")] int Puan,
        [property: DisplayName("Nem %")] double Nem,
        [property: DisplayName("Azot")] double Azot,
        [property: DisplayName("Fosfor")] double Fosfor,
        [property: DisplayName("Potasyum")] double Potasyum,
        [property: DisplayName("Demir")] double Demir,
        [property: DisplayName("Çinko")] double Cinko,
        [property: DisplayName("pH")] double PH,
        [property: DisplayName("Sorunlar")] string Uyarilar);

    public static List<Satir> Satirlar(IEnumerable<ParselDurumu> durumlar) =>
        durumlar.OrderBy(d => d.Parsel.Numara).Select(d => new Satir(
            d.Parsel.Numara, d.VerimPuani, d.Olcum.Nem, d.Olcum.Azot, d.Olcum.Fosfor, d.Olcum.Potasyum,
            d.Olcum.Demir, d.Olcum.Cinko, d.Olcum.PH,
            string.Join(", ", d.Uyarilar.Select(Kisa)))).ToList();

    /// <summary>Tabloya sığan kısa uyarı: "Nem düşük (kritik)".</summary>
    private static string Kisa(Uyari uyari) =>
        $"{Gosterim.Baslik(uyari.Tur)} {(uyari.Mesaj.Contains("fazla") ? "yüksek" : "düşük")}" +
        (uyari.Seviye == UyariSeviyesi.Kritik ? " (kritik)" : "");

    /// <summary>
    /// PDF: başlık + parsel tablosu; analiz verildiyse tablonun altına "Yapay zekâ değerlendirmesi" bölümü.
    /// Analiz paragraf paragraf ayrı metin kutuları olarak çizilir, böylece sayfa sonlarında düzgün bölünür.
    /// </summary>
    public static void PdfOlustur(string dosya, IReadOnlyList<ParselDurumu> durumlar, string havaDurumu, AnalizSonucu? analiz = null) =>
        Aktar(durumlar, (grid, _) =>
        {
            using var sistem = new PrintingSystem();
            var baglanti = new PrintableComponentLink(sistem) { Component = grid, Landscape = true };
            baglanti.CreateReportHeaderArea += (_, e) =>
            {
                float genislik = e.Graph.ClientPageSize.Width;
                e.Graph.Font = new Font("Segoe UI", 16, FontStyle.Bold);
                e.Graph.DrawString("Akıllı Zeytin Tarlası — Durum Raporu", Color.FromArgb(78, 122, 39),
                    new RectangleF(0, 0, genislik, 32), BorderSide.None);
                e.Graph.Font = new Font("Segoe UI", 10);
                e.Graph.DrawString(Ozet(durumlar, havaDurumu), Color.DimGray, new RectangleF(0, 34, genislik, 22), BorderSide.None);
            };
            if (analiz != null)
                baglanti.CreateReportFooterArea += (_, e) => AnaliziCiz(e.Graph, analiz);
            baglanti.CreateMarginalFooterArea += (_, e) =>
                e.Graph.DrawPageInfo(PageInfo.NumberOfTotal, "Sayfa {0} / {1}", Color.Gray,
                    new RectangleF(0, 0, e.Graph.ClientPageSize.Width, 20), BorderSide.None);
            baglanti.CreateDocument();
            baglanti.ExportToPdf(dosya);
        });

    private static void AnaliziCiz(BrickGraphics g, AnalizSonucu analiz)
    {
        float genislik = g.ClientPageSize.Width;
        float y = 24;
        using var olcum = Graphics.FromHwnd(IntPtr.Zero);
        using var baslikYazisi = new Font("Segoe UI", 13, FontStyle.Bold);
        using var altBaslikYazisi = new Font("Segoe UI", 11, FontStyle.Bold);
        using var metinYazisi = new Font("Segoe UI", 10);
        using var kaynakYazisi = new Font("Segoe UI", 9, FontStyle.Italic);
        var yesil = Color.FromArgb(78, 122, 39);

        void Yaz(string metin, Font yazi, Color renk, float girinti, float ustBosluk)
        {
            y += ustBosluk;
            float en = genislik - girinti;
            // Yüksekliği ekran ölçeğinde (96 dpi) ölç; uzun metin satırlara bölünür.
            float boy = olcum.MeasureString(metin, yazi, (int)en).Height * 96f / olcum.DpiY + 4;
            g.Font = yazi;
            g.BackColor = Color.White; // alt bilgi alanının varsayılan gri zemini yerine
            g.StringFormat = BrickStringFormat.Create(DevExpress.XtraPrinting.TextAlignment.TopLeft, true);
            g.DrawString(metin, renk, new RectangleF(girinti, y, en, boy), BorderSide.None);
            y += boy;
        }

        Yaz("Yapay zekâ değerlendirmesi", baslikYazisi, yesil, 0, 0);
        Yaz($"Kaynak: {analiz.Kaynak}", kaynakYazisi, Color.DimGray, 0, 0);
        foreach (var p in MetinBicimlendirici.Paragraflar(analiz.Metin))
        {
            switch (p.Tur)
            {
                case MetinBicimlendirici.ParagrafTuru.Baslik: Yaz(p.DuzMetin, altBaslikYazisi, yesil, 0, 8); break;
                case MetinBicimlendirici.ParagrafTuru.Madde: Yaz("•  " + p.DuzMetin, metinYazisi, Color.Black, 16, 2); break;
                default: Yaz(p.DuzMetin, metinYazisi, Color.Black, 0, 4); break;
            }
        }
    }

    public static void ExcelOlustur(string dosya, IReadOnlyList<ParselDurumu> durumlar) =>
        Aktar(durumlar, (grid, _) => grid.ExportToXlsx(dosya, new XlsxExportOptionsEx { SheetName = "Tarla durumu" }));

    private static string Ozet(IReadOnlyList<ParselDurumu> durumlar, string havaDurumu) =>
        $"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}    Hava: {havaDurumu}    " +
        $"Ortalama verim: {(durumlar.Count == 0 ? 0 : durumlar.Average(d => d.VerimPuani)):0}/100    " +
        $"Sorunlu parsel: {durumlar.Count(d => d.Uyarilar.Count > 0)}/{durumlar.Count}";

    /// <summary>Ekranda görünmeyen bir tablo hazırlar, verim puanını renklendirir ve aktarma işlemine verir.</summary>
    private static void Aktar(IReadOnlyList<ParselDurumu> durumlar, Action<GridControl, GridView> aktar)
    {
        using var grid = new GridControl { BindingContext = new BindingContext() };
        var gorunum = new GridView(grid);
        grid.MainView = gorunum;
        grid.DataSource = Satirlar(durumlar);
        grid.ForceInitialize();

        gorunum.OptionsPrint.UsePrintStyles = false;
        gorunum.OptionsPrint.AutoWidth = true;
        gorunum.OptionsView.ColumnAutoWidth = true;
        gorunum.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        foreach (var ad in new[] { nameof(Satir.Nem), nameof(Satir.Azot), nameof(Satir.Fosfor), nameof(Satir.Potasyum),
                     nameof(Satir.Demir), nameof(Satir.Cinko), nameof(Satir.PH) })
        {
            gorunum.Columns[ad].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            gorunum.Columns[ad].DisplayFormat.FormatString = "0.##";
        }
        gorunum.Columns[nameof(Satir.Uyarilar)].Width = 400;
        gorunum.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName != nameof(Satir.Puan) || gorunum.GetRow(e.RowHandle) is not Satir satir) return;
            var renk = Gosterim.PuanRengi(satir.Puan);
            e.Appearance.BackColor = renk;
            e.Appearance.ForeColor = Gosterim.YaziRengi(renk);
            e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
        };
        aktar(grid, gorunum);
    }
}
