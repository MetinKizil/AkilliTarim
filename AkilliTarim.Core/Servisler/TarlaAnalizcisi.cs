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

    /// <summary>0-100. Nem en ağırlıklı parametredir.</summary>
    public int VerimPuani(SensorOlcum olcum)
    {
        double toplamCeza = 0, toplamAgirlik = 0;
        foreach (var (tur, aralik) in _araliklar)
        {
            double agirlik = tur == OlcumTuru.Nem ? 3 : 1;
            toplamCeza += agirlik * Math.Min(1, aralik.SapmaOrani(olcum.DegerAl(tur)));
            toplamAgirlik += agirlik;
        }
        return toplamAgirlik == 0 ? 100 : (int)Math.Round(100 * (1 - toplamCeza / toplamAgirlik));
    }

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
