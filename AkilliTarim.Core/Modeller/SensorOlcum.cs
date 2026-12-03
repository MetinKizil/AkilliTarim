namespace AkilliTarim.Core.Modeller;

/// <summary>Bir parselden belirli bir anda okunan sensör değerleri. Nem %, mineraller ppm.</summary>
public class SensorOlcum
{
    public int Id { get; set; }
    public int ParselId { get; set; }
    public DateTime Zaman { get; set; }
    public double Nem { get; set; }
    public double Azot { get; set; }
    public double Fosfor { get; set; }
    public double Potasyum { get; set; }
    public double Demir { get; set; }
    public double Cinko { get; set; }
    public double PH { get; set; }

    public double DegerAl(OlcumTuru tur) => tur switch
    {
        OlcumTuru.Nem => Nem,
        OlcumTuru.Azot => Azot,
        OlcumTuru.Fosfor => Fosfor,
        OlcumTuru.Potasyum => Potasyum,
        OlcumTuru.Demir => Demir,
        OlcumTuru.Cinko => Cinko,
        OlcumTuru.PH => PH,
        _ => throw new ArgumentOutOfRangeException(nameof(tur))
    };

    public void DegerAta(OlcumTuru tur, double deger)
    {
        deger = Math.Round(Math.Max(0, deger), 2);
        switch (tur)
        {
            case OlcumTuru.Nem: Nem = Math.Min(deger, 100); break;
            case OlcumTuru.Azot: Azot = deger; break;
            case OlcumTuru.Fosfor: Fosfor = deger; break;
            case OlcumTuru.Potasyum: Potasyum = deger; break;
            case OlcumTuru.Demir: Demir = deger; break;
            case OlcumTuru.Cinko: Cinko = deger; break;
            case OlcumTuru.PH: PH = Math.Min(deger, 14); break;
            default: throw new ArgumentOutOfRangeException(nameof(tur));
        }
    }

    public SensorOlcum Kopyala(DateTime zaman)
    {
        var kopya = (SensorOlcum)MemberwiseClone();
        kopya.Id = 0;
        kopya.Zaman = zaman;
        return kopya;
    }
}
