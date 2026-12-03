using AkilliTarim.Core.Arayuzler;
using AkilliTarim.Core.Modeller;
using Microsoft.EntityFrameworkCore;

namespace AkilliTarim.Data;

public class EfTarlaDeposu(DbContextOptions<TarimDbContext> options) : ITarlaDeposu
{
    private TarimDbContext Ac() => new(options);

    public List<Parsel> Parseller()
    {
        using var db = Ac();
        return db.Parseller.AsNoTracking().OrderBy(p => p.Numara).ToList();
    }

    public List<ParametreAraligi> Araliklar()
    {
        using var db = Ac();
        return db.Araliklar.AsNoTracking().OrderBy(a => a.Tur).ToList();
    }

    public Dictionary<int, SensorOlcum> SonOlcumler()
    {
        using var db = Ac();
        var sonIdler = db.Olcumler.GroupBy(o => o.ParselId).Select(g => g.Max(o => o.Id));
        return db.Olcumler.AsNoTracking().Where(o => sonIdler.Contains(o.Id)).ToDictionary(o => o.ParselId);
    }

    public List<SensorOlcum> OlcumGecmisi(int parselId, int adet)
    {
        using var db = Ac();
        var liste = db.Olcumler.AsNoTracking()
            .Where(o => o.ParselId == parselId)
            .OrderByDescending(o => o.Id).Take(adet).ToList();
        liste.Reverse();
        return liste;
    }

    public List<Mudahale> Mudahaleler(int parselId)
    {
        using var db = Ac();
        return db.Mudahaleler.AsNoTracking()
            .Where(m => m.ParselId == parselId)
            .OrderByDescending(m => m.Id).ToList();
    }

    public void OlcumleriEkle(IEnumerable<SensorOlcum> olcumler)
    {
        using var db = Ac();
        db.Olcumler.AddRange(olcumler);
        db.SaveChanges();
    }

    public void MudahaleKaydet(Mudahale mudahale, SensorOlcum sonrakiOlcum)
    {
        using var db = Ac();
        db.Mudahaleler.Add(mudahale);
        db.Olcumler.Add(sonrakiOlcum);
        db.SaveChanges(); // ikisi tek işlemde kaydedilir
    }
}
