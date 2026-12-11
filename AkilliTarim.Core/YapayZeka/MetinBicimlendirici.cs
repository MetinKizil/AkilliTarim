using System.Text;
using System.Text.RegularExpressions;

namespace AkilliTarim.Core.YapayZeka;

/// <summary>
/// Yapay zekâ yanıtındaki basit Markdown'ı (başlık, madde, **kalın**) ekranda gösterilecek HTML'e çevirir.
/// Metin önce HTML olarak kaçışlanır; yanıttaki etiketler çalıştırılmaz.
/// </summary>
public static partial class MetinBicimlendirici
{
    public enum ParagrafTuru { Baslik, Madde, Metin }

    /// <summary>Bir paragraf; Metin satır içi Markdown (**kalın**, *eğik*) içerebilir.</summary>
    public record Paragraf(ParagrafTuru Tur, string Metin)
    {
        /// <summary>Biçim işaretleri temizlenmiş düz metin (PDF gibi HTML olmayan çıktılar için).</summary>
        public string DuzMetin => Metin.Replace("**", "").Replace("*", "");
    }

    /// <summary>Yanıtı başlık, madde ve düz metin paragraflarına ayırır.</summary>
    public static List<Paragraf> Paragraflar(string metin)
    {
        var sonuc = new List<Paragraf>();
        foreach (string hamSatir in metin.Replace("\r\n", "\n").Split('\n'))
        {
            string satir = hamSatir.Trim();
            if (satir.Length == 0) continue;

            var madde = MaddeDeseni().Match(satir);
            // Yapay zekâ başlıkları bazen "* **Genel Durum:**" gibi tamamı kalın bir madde olarak yazar; bunlar başlıktır.
            var kalinMadde = madde.Success ? TamKalinDeseni().Match(madde.Groups[1].Value) : Match.Empty;
            var baslik = BaslikDeseni().Match(satir);

            if (kalinMadde.Success) sonuc.Add(new Paragraf(ParagrafTuru.Baslik, BaslikMetni(kalinMadde.Groups[1].Value)));
            else if (madde.Success) sonuc.Add(new Paragraf(ParagrafTuru.Madde, madde.Groups[1].Value));
            else if (baslik.Success) sonuc.Add(new Paragraf(ParagrafTuru.Baslik, BaslikMetni(baslik.Groups[1].Value)));
            else sonuc.Add(new Paragraf(ParagrafTuru.Metin, satir));
        }
        return sonuc;
    }

    public static string Html(string metin)
    {
        var html = new StringBuilder("<html><body style='font-family:Segoe UI;font-size:10.5pt;'>");
        bool listede = false;
        foreach (var paragraf in Paragraflar(metin))
        {
            if (paragraf.Tur != ParagrafTuru.Madde && listede) { html.Append("</ul>"); listede = false; }
            switch (paragraf.Tur)
            {
                case ParagrafTuru.Baslik:
                    html.Append("<p style='font-size:12pt;font-weight:bold;color:#4E7A27;margin-top:10px;'>")
                        .Append(Satirici(paragraf.Metin)).Append("</p>");
                    break;
                case ParagrafTuru.Madde:
                    if (!listede) { html.Append("<ul>"); listede = true; }
                    html.Append("<li>").Append(Satirici(paragraf.Metin)).Append("</li>");
                    break;
                default:
                    html.Append("<p>").Append(Satirici(paragraf.Metin)).Append("</p>");
                    break;
            }
        }
        if (listede) html.Append("</ul>");
        return html.Append("</body></html>").ToString();
    }

    private static string BaslikMetni(string metin) => metin.Trim().TrimEnd(':').Replace("**", "");

    /// <summary>Satır içi biçim: önce kaçışla, sonra **kalın** ve *eğik* işaretlerini dönüştür.</summary>
    private static string Satirici(string metin)
    {
        // Yalnızca HTML'e özel karakterler kaçışlanır; Türkçe harfler olduğu gibi kalır.
        string guvenli = metin.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        guvenli = KalinDeseni().Replace(guvenli, "<b>$1</b>");
        return EgikDeseni().Replace(guvenli, "<i>$1</i>");
    }

    [GeneratedRegex(@"^(?:[-*•]|\d+[.)])\s+(.*)$")] private static partial Regex MaddeDeseni();
    [GeneratedRegex(@"^#{1,6}\s+(.*)$")] private static partial Regex BaslikDeseni();
    [GeneratedRegex(@"\*\*(.+?)\*\*")] private static partial Regex KalinDeseni();
    [GeneratedRegex(@"^\*\*([^*]+?):?\*\*:?$")] private static partial Regex TamKalinDeseni();
    [GeneratedRegex(@"(?<!\*)\*(?!\s)(.+?)(?<!\s)\*(?!\*)")] private static partial Regex EgikDeseni();
}
