using AkilliTarim.Core.Modeller;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>
/// Sayfaların ortak görünüm kuralları: yazı boyları, renkler, boşluklar ve sık kullanılan kontrollerin kurulumu.
/// Tüm sayfalar aynı ölçüleri buradan aldığı için ekranlar tutarlı görünür.
/// </summary>
public static class Tasarim
{
    public const string Yazi = "Segoe UI";

    // Renkler: beyaz zemin üzerinde okunurluk için yeterli kontrast (ikincil yazı ~5.8:1).
    public static readonly Color Ikincil = Color.FromArgb(84, 92, 100);
    public static readonly Color Kenar = Color.FromArgb(220, 224, 218);
    public static readonly Color YumusakZemin = Color.FromArgb(244, 246, 240); // hafif zeytin tonlu gri
    public static readonly Color Zeytin = Color.FromArgb(62, 107, 31);
    public static readonly Color Uyari = Color.FromArgb(154, 91, 0);
    public static readonly Color Tehlike = Color.FromArgb(170, 52, 36);

    // Boşluklar (mantıksal piksel): gruplar sıkı, bölümler arası geniş.
    public const int SayfaKenari = 24;
    public const int BolumArasi = 20;
    public const int OgeArasi = 8;

    private static readonly float Olcek = EkranOlcegi();

    /// <summary>Mantıksal pikseli ekranın DPI ölçeğine çevirir (ör. %150 ölçekte 8 → 12).</summary>
    public static int P(int mantiksal) => (int)Math.Round(mantiksal * Olcek);

    public static Padding P(int sol, int ust, int sag, int alt) => new(P(sol), P(ust), P(sag), P(alt));

    private static float EkranOlcegi()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return g.DpiX / 96f;
    }

    public static LabelControl Etiket(string metin = "", float boyut = 9.75f, bool kalin = false, Color? renk = null, bool html = false)
    {
        var etiket = new LabelControl
        {
            Text = metin,
            AllowHtmlString = html,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top
        };
        etiket.Appearance.Font = new Font(kalin ? Yazi + " Semibold" : Yazi, boyut);
        etiket.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        if (renk is { } r) etiket.Appearance.ForeColor = r;
        return etiket;
    }

    public static LabelControl SayfaBasligi(string metin) => Etiket(metin, 17f, kalin: true);
    public static LabelControl BolumBasligi(string metin) => Etiket(metin, 11f, kalin: true);
    public static LabelControl Aciklama(string metin = "") => Etiket(metin, 9.75f, renk: Ikincil, html: true);

    /// <summary>Simgeli düğme. Birincil düğme temanın vurgu rengiyle dolu çizilir; sayfada en fazla bir tane olmalı.</summary>
    public static SimpleButton Dugme(string metin, SvgImage? simge, Action tiklandi, bool birincil = false)
    {
        var dugme = new SimpleButton { Text = metin, AutoSize = true, Padding = P(10, 4, 10, 4) };
        dugme.Appearance.Font = new Font(Yazi, 9.75f);
        if (simge != null)
        {
            dugme.ImageOptions.SvgImage = simge;
            dugme.ImageOptions.SvgImageSize = new Size(16, 16);
        }
        if (birincil)
        {
            dugme.Appearance.BackColor = DXSkinColors.FillColors.Primary;
            dugme.Appearance.Font = new Font(Yazi + " Semibold", 9.75f);
        }
        dugme.Click += (_, _) => tiklandi();
        return dugme;
    }

    /// <summary>Düğmeleri soldan sağa (veya sağdan sola) dizen yatay şerit.</summary>
    public static FlowLayoutPanel DugmeSiras(bool sagaYasli, params Control[] dugmeler)
    {
        var sira = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = sagaYasli ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };
        foreach (var dugme in dugmeler)
        {
            dugme.Margin = sagaYasli ? P(OgeArasi, 0, 0, 0) : P(0, 0, OgeArasi, 0);
            sira.Controls.Add(dugme);
        }
        return sira;
    }

    /// <summary>Verilen yükseklikte boş, şeffaf ara panel.</summary>
    public static Control Bosluk(int yukseklik, DockStyle yer = DockStyle.Top) => new Panel
    {
        Dock = yer,
        Height = P(yukseklik),
        Width = P(yukseklik),
        BackColor = Color.Transparent
    };

    /// <summary>
    /// Kontrolleri yukarıdan aşağıya dizer. WinForms yerleşimi en son eklenen kontrolü en üste koyduğu için
    /// liste ters sırayla eklenir; doldur (varsa) kalan alanı kaplar.
    /// </summary>
    public static void Diz(Control kap, Control? doldur, params Control[] yukaridanAsagi)
    {
        if (doldur != null)
        {
            doldur.Dock = DockStyle.Fill;
            kap.Controls.Add(doldur);
        }
        for (int i = yukaridanAsagi.Length - 1; i >= 0; i--)
        {
            if (yukaridanAsagi[i].Dock == DockStyle.None) yukaridanAsagi[i].Dock = DockStyle.Top;
            kap.Controls.Add(yukaridanAsagi[i]);
        }
    }

    public static PanelControl Panel(Padding? ic = null, Color? zemin = null)
    {
        var panel = new PanelControl { BorderStyle = BorderStyles.NoBorder, Padding = ic ?? Padding.Empty };
        if (zemin is { } z)
        {
            panel.Appearance.BackColor = z;
            panel.Appearance.Options.UseBackColor = true;
        }
        return panel;
    }

    // ---------- Tablolar ----------

    public static GridView TabloKur(GridControl tablo, string bosMetin)
    {
        var gorunum = new GridView(tablo);
        tablo.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        gorunum.OptionsFind.AllowFindPanel = false;
        gorunum.RowHeight = 30;
        gorunum.Appearance.Row.Font = new Font(Yazi, 9.75f);
        gorunum.Appearance.HeaderPanel.Font = new Font(Yazi + " Semibold", 9f);
        gorunum.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is DateTime tarih) e.DisplayText = tarih.ToString("dd.MM.yyyy HH:mm");
        };
        // Kısa değerli sütunlar sabit ve dar; metin sütunları kalan genişliği paylaşır.
        tablo.DataSourceChanged += (_, _) =>
        {
            foreach (DevExpress.XtraGrid.Columns.GridColumn sutun in gorunum.Columns)
            {
                int? genislik = sutun.FieldName switch
                {
                    "Parsel" => 80, "Tarih" => 160, "Durum" => 135, "Konum" => 100, "Tur" => 90, "Boyut" => 100, _ => null
                };
                if (genislik is not { } g) continue;
                sutun.OptionsColumn.FixedWidth = true;
                sutun.Width = P(g);
                if (sutun.FieldName == "Parsel")
                {
                    sutun.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
                    sutun.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Center;
                }
            }
        };
        // Boş tabloda ne yapılacağını söyleyen yazı.
        gorunum.CustomDrawEmptyForeground += (_, e) =>
        {
            if (gorunum.RowCount > 0) return;
            e.DefaultDraw();
            var alan = Rectangle.Inflate(e.Bounds, -24, -24);
            using var yazi = new Font(Yazi, 10f);
            e.Cache.DrawString(bosMetin, yazi, new SolidBrush(Ikincil), alan,
                new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near });
            e.Handled = true;
        };
        return gorunum;
    }

    /// <summary>Hücreye renkli nokta ve metin çizer.</summary>
    public static void SeviyeCiz(RowCellCustomDrawEventArgs e, Color renk, string metin)
    {
        e.Appearance.DrawBackground(e.Cache, e.Bounds);
        int cap = 10, y = e.Bounds.Y + (e.Bounds.Height - cap) / 2;
        e.Cache.FillEllipse(e.Bounds.X + 8, y, cap, cap, renk);
        var yaziAlani = Rectangle.FromLTRB(e.Bounds.X + 8 + cap + 8, e.Bounds.Y, e.Bounds.Right, e.Bounds.Bottom);
        e.Appearance.DrawString(e.Cache, metin, yaziAlani);
        e.Handled = true;
    }

    /// <summary>Değerin ideal aralığa göre konumunu yatay ölçekte gösterir (yeşil bant = ideal aralık).</summary>
    public static void OlcekCiz(RowCellCustomDrawEventArgs e, double konum, UyariSeviyesi? seviye)
    {
        e.Appearance.DrawBackground(e.Cache, e.Bounds);
        var cubuk = Rectangle.Inflate(e.Bounds, -10, -(e.Bounds.Height / 2 - 3));
        if (cubuk.Width < 20) { e.Handled = true; return; }

        // Ölçek -0.5 ile 1.5 arası: ideal aralık ortadaki yarı.
        int X(double k) => cubuk.X + (int)Math.Round((Math.Clamp(k, -0.5, 1.5) + 0.5) / 2 * cubuk.Width);
        e.Cache.FillRectangle(Color.FromArgb(226, 230, 234), cubuk);
        e.Cache.FillRectangle(Color.FromArgb(150, Gosterim.Iyi), Rectangle.FromLTRB(X(0), cubuk.Y, X(1), cubuk.Bottom));

        int cap = 12, x = X(konum) - cap / 2, y = cubuk.Y + cubuk.Height / 2 - cap / 2;
        e.Cache.FillEllipse(x - 1, y - 1, cap + 2, cap + 2, Color.White);
        e.Cache.FillEllipse(x, y, cap, cap, Gosterim.SeviyeRengi(seviye));
        e.Handled = true;
    }
}
