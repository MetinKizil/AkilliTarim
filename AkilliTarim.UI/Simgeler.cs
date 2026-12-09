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

    private static SvgImage Olustur(string icerik)
    {
        string svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32">{icerik}</svg>""";
        return SvgImage.FromStream(new MemoryStream(Encoding.UTF8.GetBytes(svg)));
    }
}
