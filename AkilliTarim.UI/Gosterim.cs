using AkilliTarim.Core.Modeller;

namespace AkilliTarim.UI;

/// <summary>Arayüzde kullanılan adlar, renkler ve özet metinler.</summary>
public static class Gosterim
{
    // Doğal tonlar: zeytin yeşili, hardal, kiremit.
    public static readonly Color Iyi = Color.FromArgb(104, 159, 56);
    public static readonly Color Orta = Color.FromArgb(226, 165, 52);
    public static readonly Color Kotu = Color.FromArgb(200, 84, 62);
    public static readonly Color Toprak = Color.FromArgb(101, 72, 58);
    public static readonly Color Su = Color.FromArgb(30, 136, 229);
    public static readonly Color Notr = Color.FromArgb(96, 125, 139);

    // Puan rengi için durak noktaları: aralarındaki puanlar renk karışımıyla yumuşak geçer.
    private static readonly (int Puan, Color Renk)[] RenkDuraklari = [(0, Kotu), (30, Kotu), (65, Orta), (92, Iyi), (100, Iyi)];

    /// <summary>Puanı kiremitten hardala, hardaldan zeytin yeşiline kademeli geçen bir renge çevirir.</summary>
    public static Color PuanRengi(int puan)
    {
        puan = Math.Clamp(puan, 0, 100);
        for (int i = 1; i < RenkDuraklari.Length; i++)
        {
            var (ustPuan, ustRenk) = RenkDuraklari[i];
            if (puan > ustPuan) continue;
            var (altPuan, altRenk) = RenkDuraklari[i - 1];
            return Karistir(altRenk, ustRenk, (puan - altPuan) / (double)(ustPuan - altPuan));
        }
        return Iyi;
    }

    /// <summary>Renk açıksa koyu, koyuysa beyaz yazı rengi döner.</summary>
    public static Color YaziRengi(Color zemin) =>
        0.299 * zemin.R + 0.587 * zemin.G + 0.114 * zemin.B > 160 ? Color.FromArgb(60, 40, 10) : Color.White;

    private static Color Karistir(Color a, Color b, double t)
    {
        int Kanal(int x, int y) => (int)Math.Round(x + (y - x) * t);
        return Color.FromArgb(Kanal(a.R, b.R), Kanal(a.G, b.G), Kanal(a.B, b.B));
    }

    public static Color SeviyeRengi(UyariSeviyesi? seviye) =>
        seviye switch { null => Iyi, UyariSeviyesi.Kritik => Kotu, _ => Orta };

    public static string Hex(Color renk) => $"#{renk.R:X2}{renk.G:X2}{renk.B:X2}";

    public static string Baslik(OlcumTuru tur) => tur switch
    {
        OlcumTuru.Nem => "Nem",
        OlcumTuru.Azot => "Azot (N)",
        OlcumTuru.Fosfor => "Fosfor (P)",
        OlcumTuru.Potasyum => "Potasyum (K)",
        OlcumTuru.Demir => "Demir (Fe)",
        OlcumTuru.Cinko => "Çinko (Zn)",
        _ => "pH"
    };

    public static string Kisa(OlcumTuru tur) => tur switch
    {
        OlcumTuru.Nem => "Su",
        OlcumTuru.Azot => "N",
        OlcumTuru.Fosfor => "P",
        OlcumTuru.Potasyum => "K",
        OlcumTuru.Demir => "Fe",
        OlcumTuru.Cinko => "Zn",
        _ => "pH"
    };

    public static string Hava(HavaDurumu hava) => hava switch
    {
        HavaDurumu.Yagmur => "Yağmurlu",
        HavaDurumu.Kuraklik => "Kurak",
        _ => "Normal"
    };

    /// <summary>Müdahalenin adı: nem için "Sulama", mineraller için "Azot (N) takviyesi".</summary>
    public static string IslemAdi(OlcumTuru tur) => tur == OlcumTuru.Nem ? "Sulama" : $"{Baslik(tur)} takviyesi";

    public static string Birim(string birim) => birim == "litre" ? "L" : birim == "gram" ? "g" : birim;

    public static string Seviye(UyariSeviyesi seviye) => seviye == UyariSeviyesi.Kritik ? "Kritik" : "Dikkat";

    public static string Eksikler(ParselDurumu durum) =>
        string.Join(", ", durum.Uyarilar.Select(u => Baslik(u.Tur)).Distinct());

    /// <summary>Harita ipuçlarında gösterilen kısa özet.</summary>
    public static string Ozet(ParselDurumu durum)
    {
        var o = durum.Olcum;
        string sorun = durum.Uyarilar.Count == 0 ? "Tüm değerler ideal" : $"Sorun: {Eksikler(durum)}";
        return $"Parsel {durum.Parsel.Numara}  ·  Verim {durum.VerimPuani}/100\n" +
               $"Nem %{o.Nem:0.#}   N {o.Azot:0.#}   P {o.Fosfor:0.#}   K {o.Potasyum:0}\n" +
               $"Fe {o.Demir:0.##}   Zn {o.Cinko:0.##}   pH {o.PH:0.##}\n{sorun}";
    }
}
