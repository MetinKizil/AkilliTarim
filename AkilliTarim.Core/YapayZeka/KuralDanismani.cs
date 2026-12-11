using System.Text;
using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.YapayZeka;

/// <summary>İnternet gerektirmeyen yedek analiz: parselleri verim puanına göre sıralar.</summary>
public class KuralDanismani : ITarlaDanismani
{
    private const int ListeBoyu = 10;

    public Task<AnalizSonucu> AnalizEtAsync(IReadOnlyList<ParselDurumu> durumlar, IReadOnlyList<Gozlem> gozlemler,
        CancellationToken iptal = default)
    {
        var sorunlu = durumlar.Where(d => d.Uyarilar.Count > 0).OrderBy(d => d.VerimPuani).ToList();
        var metin = new StringBuilder();
        metin.AppendLine("## Genel durum");
        if (durumlar.Count > 0)
            metin.AppendLine($"Ortalama verim puanı: **{durumlar.Average(d => d.VerimPuani):0}/100**");
        metin.AppendLine(sorunlu.Count == 0
            ? "Tüm parseller ideal aralıkta."
            : $"{sorunlu.Count} parselde sorun var.");

        if (sorunlu.Count > 0) metin.AppendLine().AppendLine("## Öncelikli parseller (puanı en düşükten)");
        foreach (var durum in sorunlu.Take(ListeBoyu))
        {
            metin.AppendLine().AppendLine($"**Parsel {durum.Parsel.Numara}** (puan {durum.VerimPuani})");
            foreach (var uyari in durum.Uyarilar)
                metin.AppendLine($"- [{uyari.Seviye}] {uyari.Mesaj}");
        }
        if (sorunlu.Count > 0)
            metin.AppendLine().AppendLine("## Öneri")
                .AppendLine("Toplu sulama ve toplu takviye düğmeleriyle önerilen miktarları tek seferde uygulayabilirsiniz.");
        return Task.FromResult(new AnalizSonucu(metin.ToString().TrimEnd(), "Kural tabanlı analiz"));
    }
}
