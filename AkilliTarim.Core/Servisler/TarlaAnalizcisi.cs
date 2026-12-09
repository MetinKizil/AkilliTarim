using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.Servisler;

/// <summary>Eşik kurallarıyla uyarı üretir ve verim puanı hesaplar.</summary>
public class TarlaAnalizcisi
{
    private const double KritikSapma = 0.25;
    private readonly Dictionary<OlcumTuru, ParametreAraligi> _araliklar;

    public TarlaAnalizcisi(IEnumerable<ParametreAraligi> araliklar) =>
        _araliklar = araliklar.ToDictionary(a => a.Tur);

    public List<Uyari> Uyarilar(Parsel parsel, SensorOlcum olcum)
    {
        var sonuc = new List<Uyari>();
        foreach (var (tur, aralik) in _araliklar)
        {
            double deger = olcum.DegerAl(tur);
            double sapma = aralik.SapmaOrani(deger);
            if (sapma == 0) continue;

            var seviye = sapma >= KritikSapma ? UyariSeviyesi.Kritik : UyariSeviyesi.Dikkat;
            sonuc.Add(new Uyari(parsel.Numara, tur, seviye, Mesaj(parsel.Numara, tur, deger < aralik.Min)));
        }
        return sonuc.OrderByDescending(u => u.Seviye).ThenBy(u => u.Tur).ToList();
    }

    /// <summary>
    /// 0-100. Minimum yasasına göre verimi en çok eksik olan değer sınırlar; bu yüzden puanın
    /// %60'ı en kötü parametreden, %40'ı tüm parametrelerin ağırlıklı ortalamasından gelir (nem 3 kat ağırlıklı).
    /// </summary>
    public int VerimPuani(SensorOlcum olcum)
    {
        double enKotu = 0, toplamCeza = 0, toplamAgirlik = 0;
        foreach (var (tur, aralik) in _araliklar)
        {
            double ceza = Ceza(aralik.SapmaOrani(olcum.DegerAl(tur)));
            double agirlik = tur == OlcumTuru.Nem ? 3 : 1;
            enKotu = Math.Max(enKotu, ceza);
            toplamCeza += agirlik * ceza;
            toplamAgirlik += agirlik;
        }
        if (toplamAgirlik == 0) return 100;
        return (int)Math.Round(100 - 60 * enKotu - 40 * toplamCeza / toplamAgirlik);
    }

    /// <summary>Aralık dışına çıkmak en az 0.2 ceza; kritik sınırda 0.7, daha ötesinde 1.</summary>
    private static double Ceza(double sapma) => sapma == 0 ? 0 : Math.Min(1, 0.2 + 2 * sapma);

    /// <summary>Değeri ideal aralığın ortasına getirecek müdahaleyi önerir; gerek yoksa null.</summary>
    public Mudahale? Oner(SensorOlcum olcum, OlcumTuru tur)
    {
        if (tur == OlcumTuru.PH || !_araliklar.TryGetValue(tur, out var aralik)) return null;
        double deger = olcum.DegerAl(tur);
        if (deger >= aralik.Min) return null;

        Mudahale mudahale = tur == OlcumTuru.Nem ? new Sulama() : new Takviye(tur);
        mudahale.ParselId = olcum.ParselId;
        mudahale.Miktar = mudahale.MiktarHesapla(aralik.Orta - deger);
        return mudahale;
    }

    private static string Mesaj(int numara, OlcumTuru tur, bool dusuk)
    {
        if (tur == OlcumTuru.PH)
            return $"{numara} numaralı parselde pH {(dusuk ? "düşük (kireç uygulaması düşünülmeli)" : "yüksek (kükürt uygulaması düşünülmeli)")}.";
        if (!dusuk)
            return $"{numara} numaralı parselde {Ad(tur)} fazla.";
        return tur == OlcumTuru.Nem
            ? $"{numara} numaralı parsele su takviyesi gerekiyor."
            : $"{numara} numaralı parsele {Ad(tur)} takviyesi gerekiyor.";
    }

    public static string Ad(OlcumTuru tur) => tur switch
    {
        OlcumTuru.Nem => "nem",
        OlcumTuru.Azot => "azot",
        OlcumTuru.Fosfor => "fosfor",
        OlcumTuru.Potasyum => "potasyum",
        OlcumTuru.Demir => "demir",
        OlcumTuru.Cinko => "çinko",
        _ => "pH"
    };
}
