using AkilliTarim.Core.Modeller;

namespace AkilliTarim.UI;

/// <summary>Arayüzde kullanılan adlar ve renkler.</summary>
public static class Gosterim
{
    public static readonly Color Iyi = Color.FromArgb(67, 160, 71);
    public static readonly Color Orta = Color.FromArgb(253, 192, 40);
    public static readonly Color Kotu = Color.FromArgb(229, 57, 53);

    public static Color PuanRengi(int puan) => puan >= 80 ? Iyi : puan >= 50 ? Orta : Kotu;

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

    public static string Seviye(UyariSeviyesi seviye) => seviye == UyariSeviyesi.Kritik ? "Kritik" : "Dikkat";
}
