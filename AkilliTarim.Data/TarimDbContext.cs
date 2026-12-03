using AkilliTarim.Core.Modeller;
using Microsoft.EntityFrameworkCore;

namespace AkilliTarim.Data;

public class TarimDbContext(DbContextOptions<TarimDbContext> options) : DbContext(options)
{
    public DbSet<Parsel> Parseller => Set<Parsel>();
    public DbSet<SensorOlcum> Olcumler => Set<SensorOlcum>();
    public DbSet<Mudahale> Mudahaleler => Set<Mudahale>();
    public DbSet<ParametreAraligi> Araliklar => Set<ParametreAraligi>();
    public DbSet<Gozlem> Gozlemler => Set<Gozlem>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Parsel>().HasIndex(p => p.Numara).IsUnique();
        model.Entity<ParametreAraligi>().HasIndex(a => a.Tur).IsUnique();
        model.Entity<ParametreAraligi>().Property(a => a.Min);
        model.Entity<ParametreAraligi>().Property(a => a.Max);
        model.Entity<SensorOlcum>().HasIndex(o => new { o.ParselId, o.Id });

        // Kalıtım tek tabloda tutulur (Table-per-Hierarchy).
        model.Entity<Mudahale>().HasDiscriminator<string>("Tip")
            .HasValue<Sulama>("Sulama")
            .HasValue<Takviye>("Takviye");
        model.Entity<Takviye>().Property(t => t.Mineral);
    }
}
