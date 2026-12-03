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
    void MudahaleSil(int mudahaleId);

    void ParselGuncelle(Parsel parsel);
    void AralikGuncelle(ParametreAraligi aralik);

    List<Gozlem> Gozlemler(int? parselId = null);
    void GozlemEkle(Gozlem gozlem);
    void GozlemGuncelle(Gozlem gozlem);
    void GozlemSil(int gozlemId);
}
