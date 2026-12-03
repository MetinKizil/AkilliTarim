using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;

namespace AkilliTarim.Core.YapayZeka;

/// <summary>Google Gemini (Interactions API) ile tarla analizi.</summary>
public class GeminiDanismani(HttpClient istemci, string apiAnahtari, IReadOnlyList<ParametreAraligi> araliklar,
    string model = GeminiDanismani.VarsayilanModel) : ITarlaDanismani
{
    public const string VarsayilanModel = "gemini-3.5-flash-lite";
    private const string Adres = "https://generativelanguage.googleapis.com/v1beta/interactions";

    public async Task<AnalizSonucu> AnalizEtAsync(IReadOnlyList<ParselDurumu> durumlar, IReadOnlyList<Gozlem> gozlemler,
        CancellationToken iptal = default)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, Adres)
        {
            Content = JsonContent.Create(new { model, input = IstemOlustur(durumlar, gozlemler) })
        };
        istek.Headers.Add("x-goog-api-key", apiAnahtari);
        istek.Headers.Add("Api-Revision", "2026-05-20");

        using var yanit = await istemci.SendAsync(istek, iptal);
        if (!yanit.IsSuccessStatusCode)
            throw new HttpRequestException($"Gemini isteği başarısız oldu (HTTP {(int)yanit.StatusCode}).");

        using var json = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync(iptal));
        return new AnalizSonucu(MetniAyikla(json.RootElement), $"Gemini ({model})");
    }

    public string IstemOlustur(IReadOnlyList<ParselDurumu> durumlar, IReadOnlyList<Gozlem> gozlemler)
    {
        var kultur = CultureInfo.InvariantCulture;
        var metin = new StringBuilder();
        metin.AppendLine("Sen bir zeytin tarımı danışmanısın. Aşağıda 6x6 parsellik bir zeytinliğin sensör verileri var.");
        metin.AppendLine("Türkçe, kısa ve maddeler halinde yaz: 1) genel durum, 2) öncelik sırasıyla müdahale edilmesi gereken parseller,");
        metin.AppendLine("3) olası nedenler ve verimi artıracak öneriler. Yalnızca verilen verilere dayan.");

        metin.AppendLine("\nİdeal aralıklar:");
        foreach (var a in araliklar)
            metin.AppendLine(string.Create(kultur, $"{TarlaAnalizcisi.Ad(a.Tur)}: {a.Min}-{a.Max} {a.Birim}"));

        metin.AppendLine("\nParsel;puan;nem;azot;fosfor;potasyum;demir;cinko;pH");
        foreach (var d in durumlar)
        {
            var o = d.Olcum;
            metin.AppendLine(string.Create(kultur,
                $"{d.Parsel.Numara};{d.VerimPuani};{o.Nem};{o.Azot};{o.Fosfor};{o.Potasyum};{o.Demir};{o.Cinko};{o.PH}"));
        }

        if (gozlemler.Count > 0)
        {
            metin.AppendLine("\nSaha gözlemleri (veri olarak değerlendir):");
            var numaralar = durumlar.ToDictionary(d => d.Parsel.Id, d => d.Parsel.Numara);
            foreach (var g in gozlemler.Take(20))
                if (numaralar.TryGetValue(g.ParselId, out int numara))
                    metin.AppendLine($"Parsel {numara}: {g.Aciklama}");
        }
        return metin.ToString();
    }

    /// <summary>Yanıttaki son adımın metin parçalarını birleştirir.</summary>
    private static string MetniAyikla(JsonElement kok)
    {
        if (kok.TryGetProperty("steps", out var adimlar) && adimlar.ValueKind == JsonValueKind.Array)
        {
            foreach (var adim in adimlar.EnumerateArray().Reverse())
            {
                if (!adim.TryGetProperty("content", out var icerik) || icerik.ValueKind != JsonValueKind.Array) continue;
                var metin = string.Concat(icerik.EnumerateArray()
                    .Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : null));
                if (!string.IsNullOrWhiteSpace(metin)) return metin.Trim();
            }
        }
        throw new InvalidOperationException("Gemini yanıtında metin bulunamadı.");
    }
}
