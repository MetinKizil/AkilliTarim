using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.Data;
using Microsoft.Data.Sqlite;

namespace AkilliTarim.Tests;

public class TarlaTestleri : IDisposable
{
    private readonly string _dosya = Path.Combine(Path.GetTempPath(), $"tarim-test-{Guid.NewGuid():N}.db");
    private readonly EfTarlaDeposu _depo;
    private readonly TarlaServisi _servis;

    public TarlaTestleri()
    {
        var secenekler = VeritabaniKurucu.Secenekler(_dosya);
        VeritabaniKurucu.Hazirla(secenekler, new Random(1));
        _depo = new EfTarlaDeposu(secenekler);
        _servis = new TarlaServisi(_depo, new SimuleSensor(new Random(2)));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_dosya);
    }

    [Fact]
    public void Tarla_36_parselle_kurulur() => Assert.Equal(36, _servis.Durumlar().Count);

    [Fact]
    public void Kuraklikta_nem_duser_yagmurda_artar()
    {
        double Ortalama() => _servis.Durumlar().Average(d => d.Olcum.Nem);

        double ilk = Ortalama();
        _servis.Hava = HavaDurumu.Kuraklik;
        _servis.Ilerlet();
        double kurak = Ortalama();
        _servis.Hava = HavaDurumu.Yagmur;
        _servis.Ilerlet();

        Assert.True(kurak < ilk);
        Assert.True(Ortalama() > kurak);
    }

    [Fact]
    public void Kuru_parsel_uyari_verir_sulama_sonrasi_duzelir()
    {
        _servis.Hava = HavaDurumu.Kuraklik;
        for (int i = 0; i < 12; i++) _servis.Ilerlet();
        var parsel = _servis.Durumlar().First();
        Assert.Contains(parsel.Uyarilar, u => u.Tur == OlcumTuru.Nem);

        var oneri = _servis.Oner(parsel.Parsel.Id, OlcumTuru.Nem);
        Assert.IsType<Sulama>(oneri);
        _servis.Uygula(oneri!);

        var sonra = _servis.Durumlar().First();
        Assert.DoesNotContain(sonra.Uyarilar, u => u.Tur == OlcumTuru.Nem);
        Assert.True(sonra.VerimPuani > parsel.VerimPuani);
        Assert.IsType<Sulama>(Assert.Single(_depo.Mudahaleler(parsel.Parsel.Id)));
    }

    [Fact]
    public void Takviye_veritabanindan_mineraliyle_okunur()
    {
        _servis.Uygula(new Takviye(OlcumTuru.Demir) { ParselId = 1, Miktar = 50 });
        var kayit = Assert.IsType<Takviye>(Assert.Single(_depo.Mudahaleler(1)));
        Assert.Equal(OlcumTuru.Demir, kayit.Mineral);
    }

    [Fact]
    public void Gecersiz_girdiler_reddedilir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sulama { Miktar = -1 });
        Assert.Throws<ArgumentException>(() => new Takviye(OlcumTuru.PH));
        Assert.Throws<ArgumentException>(() => new ParametreAraligi(OlcumTuru.Nem, 40, 20, "%"));
    }
}
