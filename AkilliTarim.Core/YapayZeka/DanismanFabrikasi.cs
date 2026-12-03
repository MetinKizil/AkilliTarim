using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.YapayZeka;

public static class DanismanFabrikasi
{
    /// <summary>GEMINI_API_KEY tanımlıysa Gemini (yedekli), değilse kural tabanlı danışman döner.</summary>
    public static ITarlaDanismani Olustur(HttpClient istemci, IReadOnlyList<ParametreAraligi> araliklar)
    {
        var yedek = new KuralDanismani();
        string? anahtar = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(anahtar)) return yedek;

        string? model = Environment.GetEnvironmentVariable("GEMINI_MODEL");
        var gemini = new GeminiDanismani(istemci, anahtar.Trim(), araliklar,
            string.IsNullOrWhiteSpace(model) ? GeminiDanismani.VarsayilanModel : model.Trim());
        return new YedekliDanisman(gemini, yedek);
    }
}
