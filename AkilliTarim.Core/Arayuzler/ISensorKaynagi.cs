using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.Arayuzler;

/// <summary>Sensör verisi üreten kaynak. Gerçek sensör gelirse bu arayüzü uygulaması yeterli.</summary>
public interface ISensorKaynagi
{
    SensorOlcum Oku(SensorOlcum onceki, HavaDurumu hava, DateTime zaman);
}
