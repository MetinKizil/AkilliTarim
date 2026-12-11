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

    /// <summary>Bu ölçüm türünde ideal alt sınırın altına düşmüş tüm parseller için önerilen müdahaleler.</summary>
    public List<Mudahale> TopluOneriler(OlcumTuru tur)
    {
        var analizci = Analizci();
        return depo.SonOlcumler().Values
            .Select(o => analizci.Oner(o, tur))
            .OfType<Mudahale>()
            .OrderBy(m => m.ParselId)
            .ToList();
    }

    /// <summary>Birden çok müdahaleyi tek komutla uygular. Önce hepsini doğrular, sonra uygular.</summary>
    public int TopluUygula(IReadOnlyCollection<Mudahale> mudahaleler)
    {
        if (mudahaleler.Count == 0) throw new ArgumentException("Uygulanacak parsel seçilmedi.");
        if (mudahaleler.Any(m => m.Miktar <= 0)) throw new ArgumentException("Tüm miktarlar sıfırdan büyük olmalı.");
        if (mudahaleler.GroupBy(m => (m.ParselId, m.HedefTur)).Any(g => g.Count() > 1))
            throw new ArgumentException("Aynı parsele aynı işlem iki kez seçilmiş.");

        foreach (var mudahale in mudahaleler) Uygula(mudahale);
        return mudahaleler.Count;
    }

    /// <summary>
    /// Bugün yapılması gerekenler: önce kritik olanlar, sonra uzaktan uygulanabilen sulama/takviyeler,
    /// en sonda sahada bakılması gereken sorunlar (pH, fazla mineral).
    /// </summary>
    public List<Yapilacak> Yapilacaklar()
    {
        var durumlar = Durumlar();
        var numaralar = durumlar.ToDictionary(d => d.Parsel.Id, d => d.Parsel.Numara);
        var araliklar = depo.Araliklar().ToDictionary(a => a.Tur);
        var uyarilar = durumlar.SelectMany(d => d.Uyarilar.Select(u => (Durum: d, Uyari: u))).ToList();
        var liste = new List<Yapilacak>();

        foreach (var tur in Enum.GetValues<OlcumTuru>().Where(t => t != OlcumTuru.PH))
        {
            var oneriler = TopluOneriler(tur).Where(m => numaralar.ContainsKey(m.ParselId)).ToList();
            if (oneriler.Count == 0) continue;
            var parseller = oneriler.Select(m => numaralar[m.ParselId]).OrderBy(n => n).ToList();
            var seviye = uyarilar.Where(x => x.Uyari.Tur == tur && parseller.Contains(x.Durum.Parsel.Numara))
                .Select(x => x.Uyari.Seviye).DefaultIfEmpty(UyariSeviyesi.Dikkat).Max();
            liste.Add(new Yapilacak(tur, seviye, parseller, oneriler, Yuksek: false));
        }

        // Önerisi olmayan uyarılar: uzaktan düzeltilemez, türüne ve yönüne göre gruplanır.
        var kapsanan = liste.SelectMany(y => y.Parseller.Select(n => (n, y.Tur))).ToHashSet();
        liste.AddRange(uyarilar
            .Where(x => !kapsanan.Contains((x.Durum.Parsel.Numara, x.Uyari.Tur)))
            .GroupBy(x => (x.Uyari.Tur, Yuksek: araliklar.TryGetValue(x.Uyari.Tur, out var a) && x.Durum.Olcum.DegerAl(x.Uyari.Tur) > a.Max))
            .Select(g => new Yapilacak(g.Key.Tur, g.Max(x => x.Uyari.Seviye),
                g.Select(x => x.Durum.Parsel.Numara).Distinct().OrderBy(n => n).ToList(), [], g.Key.Yuksek)));

        return liste.OrderByDescending(y => y.Seviye).ThenByDescending(y => y.Uygulanabilir).ThenBy(y => y.Tur).ToList();
    }

    /// <summary>Parselin son ölçümleri, eskiden yeniye (grafik için).</summary>
    public List<SensorOlcum> OlcumGecmisi(int parselId, int adet) => depo.OlcumGecmisi(parselId, adet);

    /// <summary>Tarlanın güncel durumunu ve saha gözlemlerini danışmana (Gemini veya kural tabanlı) gönderir.</summary>
    public Task<YapayZeka.AnalizSonucu> AnalizEtAsync(YapayZeka.ITarlaDanismani danisman, CancellationToken iptal = default) =>
        danisman.AnalizEtAsync(Durumlar(), depo.Gozlemler(), iptal);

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
