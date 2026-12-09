using AkilliTarim.Core.Servisler;

namespace AkilliTarim.Core.Modeller;

/// <summary>Bir parsele uzaktan yapılan işlem (sulama veya takviye).</summary>
public abstract class Mudahale
{
    private double _miktar;

    public int Id { get; set; }
    public int ParselId { get; set; }
    public DateTime Zaman { get; set; }

    public double Miktar
    {
        get => _miktar;
        set => _miktar = value > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Miktar sıfırdan büyük olmalı.");
    }

    public abstract OlcumTuru HedefTur { get; }
    public abstract string Birim { get; }

    /// <summary>Geçmiş listesinde görünen ad (ör. "Sulama", "Azot takviyesi").</summary>
    public abstract string Aciklama { get; }

    /// <summary>Hedef değeri 1 birim yükseltmek için gereken miktar.</summary>
    public abstract double BirimBasinaMiktar { get; }

    public double MiktarHesapla(double artis) => Math.Round(Math.Max(0, artis) * BirimBasinaMiktar, 1);

    public void Uygula(SensorOlcum olcum) =>
        olcum.DegerAta(HedefTur, olcum.DegerAl(HedefTur) + Miktar / BirimBasinaMiktar);

    /// <summary>Ölçüm türüne uygun müdahaleyi oluşturur: nem için sulama, mineraller için takviye.</summary>
    public static Mudahale Olustur(OlcumTuru tur, int parselId)
    {
        Mudahale mudahale = tur == OlcumTuru.Nem ? new Sulama() : new Takviye(tur);
        mudahale.ParselId = parselId;
        return mudahale;
    }
}

public class Sulama : Mudahale
{
    public override OlcumTuru HedefTur => OlcumTuru.Nem;
    public override string Birim => "litre";
    public override string Aciklama => "Sulama";
    public override double BirimBasinaMiktar => 100; // nemi %1 artırmak için litre
}

public class Takviye : Mudahale
{
    public OlcumTuru Mineral { get; private set; }
    public override OlcumTuru HedefTur => Mineral;
    public override string Birim => "gram";
    public override string Aciklama => $"{TarlaAnalizcisi.Ad(Mineral)} takviyesi";

    public override double BirimBasinaMiktar => Mineral switch
    {
        OlcumTuru.Azot => 40,
        OlcumTuru.Fosfor => 35,
        OlcumTuru.Potasyum => 10,
        OlcumTuru.Demir => 25,
        _ => 20 // çinko
    };

    private Takviye() { }

    public Takviye(OlcumTuru mineral)
    {
        if (mineral is OlcumTuru.Nem or OlcumTuru.PH)
            throw new ArgumentException("Takviye yalnızca mineraller için yapılabilir.");
        Mineral = mineral;
    }
}
