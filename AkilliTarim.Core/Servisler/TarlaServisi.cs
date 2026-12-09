using AkilliTarim.Core.Arayuzler;
using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.Servisler;

/// <summary>Arayüzün kullandığı iş mantığı: simülasyonu ilerletir, durumu getirir, müdahale uygular.</summary>
public class TarlaServisi(ITarlaDeposu depo, ISensorKaynagi sensor)
{
    public HavaDurumu Hava { get; set; } = HavaDurumu.Normal;

    /// <summary>Tüm parsellerden yeni ölçüm alır.</summary>
    public void Ilerlet()
    {
        var zaman = DateTime.Now;
        depo.OlcumleriEkle(depo.SonOlcumler().Values.Select(o => sensor.Oku(o, Hava, zaman)).ToList());
    }

    public List<ParselDurumu> Durumlar()
    {
        var analizci = Analizci();
        var olcumler = depo.SonOlcumler();
        return depo.Parseller()
            .Where(p => olcumler.ContainsKey(p.Id))
            .Select(p => new ParselDurumu(p, olcumler[p.Id], analizci.VerimPuani(olcumler[p.Id]), analizci.Uyarilar(p, olcumler[p.Id])))
            .ToList();
    }

    public List<ParametreAraligi> Araliklar() => depo.Araliklar();

    public Mudahale? Oner(int parselId, OlcumTuru tur) => Analizci().Oner(SonOlcum(parselId), tur);

    public void Uygula(Mudahale mudahale)
    {
        mudahale.Zaman = DateTime.Now;
        var sonraki = SonOlcum(mudahale.ParselId).Kopyala(mudahale.Zaman);
        mudahale.Uygula(sonraki);
        depo.MudahaleKaydet(mudahale, sonraki);
    }

    private TarlaAnalizcisi Analizci() => new(depo.Araliklar());

    private SensorOlcum SonOlcum(int parselId) =>
        depo.SonOlcumler().TryGetValue(parselId, out var olcum)
            ? olcum
            : throw new InvalidOperationException("Parsele ait ölçüm bulunamadı.");
}
