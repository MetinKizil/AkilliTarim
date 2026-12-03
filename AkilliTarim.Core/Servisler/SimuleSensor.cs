using AkilliTarim.Core.Arayuzler;
using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.Servisler;

/// <summary>Hayali sensör: değerler zamanla azalır, hava durumu nemi etkiler.</summary>
public class SimuleSensor(Random rastgele) : ISensorKaynagi
{
    public SensorOlcum Oku(SensorOlcum onceki, HavaDurumu hava, DateTime zaman)
    {
        var yeni = onceki.Kopyala(zaman);

        double nemDegisimi = hava switch
        {
            HavaDurumu.Yagmur => Arasi(1.5, 3.0),
            HavaDurumu.Kuraklik => -Arasi(1.0, 2.0),
            _ => -Arasi(0.1, 0.5)
        };
        yeni.DegerAta(OlcumTuru.Nem, onceki.Nem + nemDegisimi);

        Azalt(yeni, OlcumTuru.Azot, 0.25);
        Azalt(yeni, OlcumTuru.Fosfor, 0.12);
        Azalt(yeni, OlcumTuru.Potasyum, 1.2);
        Azalt(yeni, OlcumTuru.Demir, 0.05);
        Azalt(yeni, OlcumTuru.Cinko, 0.012);
        yeni.DegerAta(OlcumTuru.PH, onceki.PH + Arasi(-0.03, 0.03));
        return yeni;
    }

    private void Azalt(SensorOlcum olcum, OlcumTuru tur, double enFazla) =>
        olcum.DegerAta(tur, olcum.DegerAl(tur) - Arasi(0, enFazla));

    private double Arasi(double min, double max) => min + rastgele.NextDouble() * (max - min);
}
