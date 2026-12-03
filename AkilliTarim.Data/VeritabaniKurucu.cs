using AkilliTarim.Core.Modeller;
using Microsoft.EntityFrameworkCore;

namespace AkilliTarim.Data;

/// <summary>Veritabanını oluşturur ve boşsa 6x6 zeytin tarlasını doldurur.</summary>
public static class VeritabaniKurucu
{
    public const int Boyut = 6;

    public static DbContextOptions<TarimDbContext> Secenekler(string dosyaYolu) =>
        new DbContextOptionsBuilder<TarimDbContext>().UseSqlite($"Data Source={dosyaYolu}").Options;

    public static void Hazirla(DbContextOptions<TarimDbContext> options, Random rastgele)
    {
        using var db = new TarimDbContext(options);
        db.Database.EnsureCreated();
        if (db.Parseller.Any()) return;

        // Zeytin için demo amaçlı yaklaşık değerler; arayüzden değiştirilebilir.
        db.Araliklar.AddRange(
            new ParametreAraligi(OlcumTuru.Nem, 25, 40, "%"),
            new ParametreAraligi(OlcumTuru.Azot, 20, 40, "ppm"),
            new ParametreAraligi(OlcumTuru.Fosfor, 10, 25, "ppm"),
            new ParametreAraligi(OlcumTuru.Potasyum, 150, 300, "ppm"),
            new ParametreAraligi(OlcumTuru.Demir, 4.5, 10, "ppm"),
            new ParametreAraligi(OlcumTuru.Cinko, 0.7, 2, "ppm"),
            new ParametreAraligi(OlcumTuru.PH, 6.5, 8, ""));

        double Arasi(double min, double max) => Math.Round(min + rastgele.NextDouble() * (max - min), 2);

        for (int i = 0; i < Boyut * Boyut; i++)
        {
            var parsel = new Parsel { Numara = i + 1, Satir = i / Boyut, Sutun = i % Boyut, AgacSayisi = rastgele.Next(18, 26) };
            parsel.Olcumler.Add(new SensorOlcum
            {
                Zaman = DateTime.Now,
                Nem = Arasi(23, 40),
                Azot = Arasi(19, 40),
                Fosfor = Arasi(9.5, 25),
                Potasyum = Arasi(145, 300),
                Demir = Arasi(4.3, 10),
                Cinko = Arasi(0.67, 2),
                PH = Arasi(6.6, 7.9)
            });
            db.Parseller.Add(parsel);
        }
        db.SaveChanges();
    }
}
