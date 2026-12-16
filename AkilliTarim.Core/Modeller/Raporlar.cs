namespace AkilliTarim.Core.Modeller;

/// <summary>Yuksek: değer ideal aralığın üstünde; değilse altında.</summary>
public record Uyari(int ParselNumara, OlcumTuru Tur, UyariSeviyesi Seviye, string Mesaj, bool Yuksek);

public record ParselDurumu(Parsel Parsel, SensorOlcum Olcum, int VerimPuani, IReadOnlyList<Uyari> Uyarilar);

/// <summary>
/// "Bugün yapılacaklar" listesindeki bir iş. Önerisi varsa uzaktan uygulanabilir (sulama/takviye);
/// yoksa (pH, fazla mineral) sahada bakılması gereken bir sorundur.
/// </summary>
public record Yapilacak(OlcumTuru Tur, UyariSeviyesi Seviye, IReadOnlyList<int> Parseller, IReadOnlyList<Mudahale> Oneriler, bool Yuksek)
{
    public bool Uygulanabilir => Oneriler.Count > 0;
    public double ToplamMiktar => Oneriler.Sum(m => m.Miktar);
}
