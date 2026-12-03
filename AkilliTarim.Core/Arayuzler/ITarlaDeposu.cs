using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.Arayuzler;

/// <summary>Veri erişim sözleşmesi.</summary>
public interface ITarlaDeposu
{
    List<Parsel> Parseller();
    List<ParametreAraligi> Araliklar();
    Dictionary<int, SensorOlcum> SonOlcumler();
    List<SensorOlcum> OlcumGecmisi(int parselId, int adet);
    List<Mudahale> Mudahaleler(int parselId);
    void OlcumleriEkle(IEnumerable<SensorOlcum> olcumler);
    void MudahaleKaydet(Mudahale mudahale, SensorOlcum sonrakiOlcum);
}
