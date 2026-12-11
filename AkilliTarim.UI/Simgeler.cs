using System.IO;
using System.Text;
using DevExpress.Utils.Svg;

namespace AkilliTarim.UI;

/// <summary>Şerit menü simgeleri (vektörel, her ölçekte net görünür).</summary>
public static class Simgeler
{
    public static SvgImage Yenile => Olustur(
        """<path d="M16 4a12 12 0 0 1 11.3 8l2.2-1-1.2 7.2-6.3-3.6 2.3-1A9 9 0 0 0 7.6 12.5L4.8 11.6A12 12 0 0 1 16 4z" fill="#43A047"/><path d="M16 28A12 12 0 0 1 4.7 20l-2.2 1 1.2-7.2 6.3 3.6-2.3 1a9 9 0 0 0 16.7 1.1l2.8.9A12 12 0 0 1 16 28z" fill="#43A047"/>""");

    public static SvgImage Normal => Olustur(
        """<circle cx="20" cy="11" r="6" fill="#FBC02D"/><path d="M8 26h15a5 5 0 0 0 0-10 7 7 0 0 0-13.3 1.5A4.3 4.3 0 0 0 8 26z" fill="#90A4AE"/>""");

    public static SvgImage Yagmur => Olustur(
        """<path d="M8 19h16a5 5 0 0 0 0-10 7 7 0 0 0-13.3 1.5A4.3 4.3 0 0 0 8 19z" fill="#78909C"/><path d="M11 22l-2 6h2l2-6z M17 22l-2 6h2l2-6z M23 22l-2 6h2l2-6z" fill="#1E88E5"/>""");

    public static SvgImage Kurak => Olustur(
        """<circle cx="16" cy="12" r="6" fill="#FB8C00"/><path d="M15 1h2v4h-2z M15 19h0z M4 11h4v2H4z M24 11h4v2h-4z M6.3 3.7l1.4-1.4 2.8 2.8-1.4 1.4z M21.5 5.1l2.8-2.8 1.4 1.4-2.8 2.8z" fill="#FB8C00"/><path d="M2 22h28v8H2z" fill="#A1887F"/><path d="M9 22l2 3-2 2 1 3h1l-1-3 2-2-2-3z M20 22l-1 3 3 2v3h1v-3l-3-2 1-3z" fill="#5D4037"/>""");

    public static SvgImage Kup => Olustur(
        """<path d="M16 3l12 6-12 6L4 9z" fill="#9CCC65"/><path d="M4 9l12 6v14L4 23z" fill="#689F38"/><path d="M28 9L16 15v14l12-6z" fill="#33691E"/>""");

    public static SvgImage Damla => Olustur(
        """<path d="M16 3S7 13.5 7 19.5a9 9 0 0 0 18 0C25 13.5 16 3 16 3z" fill="#1E88E5"/>""");

    public static SvgImage Filiz => Olustur(
        """<path d="M15 14h2v15h-2z" fill="#6D4C41"/><path d="M16 15c0-7 5-11 12-11 0 7-5 11-12 11z" fill="#7CB342"/><path d="M16 18c0-6-5-9-12-9 0 6 5 9 12 9z" fill="#9CCC65"/>""");

    public static SvgImage Kalem => Olustur(
        """<path d="M5 23.5V27h3.5L23 12.5 19.5 9z" fill="#546E7A"/><path d="M21 7.5l3.5 3.5 2.3-2.3a1.4 1.4 0 0 0 0-2l-1.5-1.5a1.4 1.4 0 0 0-2 0z" fill="#E57373"/>""");

    public static SvgImage Disli => Olustur(
        """<path d="M14 2h4v5h-4z M14 25h4v5h-4z M2 14h5v4H2z M25 14h5v4h-5z M5.6 8.4l2.8-2.8 3.5 3.5-2.8 2.8z M20.1 22.9l2.8-2.8 3.5 3.5-2.8 2.8z M5.6 23.6l3.5-3.5 2.8 2.8-3.5 3.5z M20.1 9.1l3.5-3.5 2.8 2.8-3.5 3.5z" fill="#78909C"/><circle cx="16" cy="16" r="9" fill="#78909C"/><circle cx="16" cy="16" r="4" fill="#FFFFFF"/>""");

    public static SvgImage Ekle => Olustur(
        """<path d="M14 5h4v9h9v4h-9v9h-4v-9H5v-4h9z" fill="#43A047"/>""");

    public static SvgImage Sil => Olustur(
        """<path d="M11 4h10v3h6v3H5V7h6z" fill="#E53935"/><path d="M7 11h18l-1.5 17h-15z" fill="#E57373"/>""");

    public static SvgImage Yildiz => Olustur(
        """<path d="M13 3l2.5 7.5L23 13l-7.5 2.5L13 23l-2.5-7.5L3 13l7.5-2.5z" fill="#8E24AA"/><path d="M24 18l1.2 3.8L29 23l-3.8 1.2L24 28l-1.2-3.8L19 23l3.8-1.2z" fill="#F9A825"/>""");

    public static SvgImage Excel => Olustur(
        """<path d="M5 4h16l6 6v18H5z" fill="#2E7D32"/><path d="M10 13l3 4.5-3 4.5h2.6l1.7-2.8 1.7 2.8h2.6l-3-4.5 3-4.5H16.6l-1.7 2.8-1.7-2.8z" fill="#FFFFFF"/>""");

    public static SvgImage Pdf => Olustur(
        """<path d="M5 4h16l6 6v18H5z" fill="#C62828"/><path d="M9 15h14v2H9zM9 19h14v2H9zM9 23h9v2H9z" fill="#FFFFFF"/>""");

    // ---------- Menü simgeleri: tek renk, aynı çizgi kalınlığı ----------

    private const string Cizgi = "fill=\"none\" stroke=\"#4A5560\" stroke-width=\"2.4\" stroke-linecap=\"round\" stroke-linejoin=\"round\"";

    public static SvgImage MenuBugun => Olustur($"""<g {Cizgi}><circle cx="16" cy="16" r="5.5"/><path d="M16 3.5v3M16 25.5v3M3.5 16h3M25.5 16h3M7.2 7.2l2.1 2.1M22.7 22.7l2.1 2.1M7.2 24.8l2.1-2.1M22.7 9.3l2.1-2.1"/></g>""");
    public static SvgImage MenuTarla => Olustur($"""<g {Cizgi}><rect x="4.5" y="4.5" width="9.5" height="9.5" rx="2"/><rect x="18" y="4.5" width="9.5" height="9.5" rx="2"/><rect x="4.5" y="18" width="9.5" height="9.5" rx="2"/><rect x="18" y="18" width="9.5" height="9.5" rx="2"/></g>""");
    public static SvgImage MenuSulama => Olustur($"""<g {Cizgi}><path d="M16 4s-8.5 9.8-8.5 15.5a8.5 8.5 0 0 0 17 0C24.5 13.8 16 4 16 4z"/><path d="M12 20.5a4 4 0 0 0 4 4"/></g>""");
    public static SvgImage MenuGecmis => Olustur($"""<g {Cizgi}><circle cx="16" cy="16" r="11.5"/><path d="M16 9.5V16l4.5 3"/></g>""");
    public static SvgImage MenuNot => Olustur($"""<g {Cizgi}><rect x="6.5" y="4" width="19" height="24" rx="2.5"/><path d="M11 11h10M11 16h10M11 21h6"/></g>""");
    public static SvgImage MenuDanisman => Olustur($"""<g {Cizgi}><path d="M5 7.5A2.5 2.5 0 0 1 7.5 5h17A2.5 2.5 0 0 1 27 7.5v12a2.5 2.5 0 0 1-2.5 2.5H13l-6 5v-5H7.5A2.5 2.5 0 0 1 5 19.5z"/><path d="M11 12h10M11 16h6"/></g>""");
    public static SvgImage MenuRapor => Olustur($"""<g {Cizgi}><path d="M8 4h11l6 6v18H8z"/><path d="M19 4v6h6M12 16h9M12 20h9M12 24h5"/></g>""");
    public static SvgImage MenuAyarlar => Olustur($"""<g {Cizgi}><path d="M5 9h13M24 9h3M5 16h4M15 16h12M5 23h11M22 23h5"/><circle cx="21" cy="9" r="3"/><circle cx="12" cy="16" r="3"/><circle cx="19" cy="23" r="3"/></g>""");
    public static SvgImage Uyari => Olustur($"""<g fill="none" stroke="#9A5B00" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M16 4.5L3.5 26.5h25z"/><path d="M16 13v6M16 22.5v.5"/></g>""");
    public static SvgImage Mesaj => Olustur($"""<g fill="none" stroke="#3E6B1F" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M5 7.5A2.5 2.5 0 0 1 7.5 5h17A2.5 2.5 0 0 1 27 7.5v12a2.5 2.5 0 0 1-2.5 2.5H13l-6 5v-5H7.5A2.5 2.5 0 0 1 5 19.5z"/><path d="M11 12h10M11 16h6"/></g>""");
    public static SvgImage Tamam => Olustur($"""<g fill="none" stroke="#3E6B1F" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><circle cx="16" cy="16" r="11.5"/><path d="M10.5 16.5l4 4 7-8"/></g>""");
    public static SvgImage Klasor => Olustur($"""<g {Cizgi}><path d="M4 9a2 2 0 0 1 2-2h6l3 3h11a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2z"/></g>""");

    private static SvgImage Olustur(string icerik)
    {
        string svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32">{icerik}</svg>""";
        return SvgImage.FromStream(new MemoryStream(Encoding.UTF8.GetBytes(svg)));
    }
}
