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

    /// <summary>Müdahale uygulanırsa ölçümün ne olacağını kaydetmeden hesaplar.</summary>
    public SensorOlcum Onizle(Mudahale mudahale)
    {
        var sonraki = SonOlcum(mudahale.ParselId).Kopyala(DateTime.Now);
        mudahale.Uygula(sonraki);
        return sonraki;
    }

    public void Uygula(Mudahale mudahale)
    {
        if (mudahale.Miktar <= 0) throw new ArgumentException("Miktar sıfırdan büyük olmalı.");
        mudahale.Zaman = DateTime.Now;
        var sonraki = SonOlcum(mudahale.ParselId).Kopyala(mudahale.Zaman);
        mudahale.Uygula(sonraki);
        depo.MudahaleKaydet(mudahale, sonraki);
    }

    public List<Mudahale> Mudahaleler(int parselId) => depo.Mudahaleler(parselId);
    public void MudahaleSil(int mudahaleId) => depo.MudahaleSil(mudahaleId);

    public List<Gozlem> Gozlemler(int? parselId = null) => depo.Gozlemler(parselId);
    public void GozlemSil(int gozlemId) => depo.GozlemSil(gozlemId);

    /// <summary>Yeni gözlemi ekler, var olanı günceller.</summary>
    public void GozlemKaydet(Gozlem gozlem)
    {
        if (gozlem.Id == 0) depo.GozlemEkle(gozlem);
        else depo.GozlemGuncelle(gozlem);
    }

    public void ParselGuncelle(Parsel parsel) => depo.ParselGuncelle(parsel);
    public void AralikGuncelle(ParametreAraligi aralik) => depo.AralikGuncelle(aralik);

    private TarlaAnalizcisi Analizci() => new(depo.Araliklar());

    private SensorOlcum SonOlcum(int parselId) =>
        depo.SonOlcumler().TryGetValue(parselId, out var olcum)
            ? olcum
            : throw new InvalidOperationException("Parsele ait ölçüm bulunamadı.");
}
