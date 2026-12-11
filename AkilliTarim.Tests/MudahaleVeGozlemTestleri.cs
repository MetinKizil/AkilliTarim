using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.Data;
using Microsoft.Data.Sqlite;

namespace AkilliTarim.Tests;

public class MudahaleVeGozlemTestleri : IDisposable
{
    private readonly string _dosya = Path.Combine(Path.GetTempPath(), $"tarim-test-{Guid.NewGuid():N}.db");
    private readonly TarlaServisi _servis;

    public MudahaleVeGozlemTestleri()
    {
        var secenekler = VeritabaniKurucu.Secenekler(_dosya);
        VeritabaniKurucu.Hazirla(secenekler, new Random(1));
        _servis = new TarlaServisi(new EfTarlaDeposu(secenekler), new SimuleSensor(new Random(2)));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_dosya);
    }

    [Theory]
    [InlineData(OlcumTuru.Nem, typeof(Sulama), "Sulama")]
    [InlineData(OlcumTuru.Cinko, typeof(Takviye), "çinko takviyesi")]
    public void Fabrika_dogru_mudahaleyi_olusturur(OlcumTuru tur, Type beklenen, string aciklama)
    {
        var mudahale = Mudahale.Olustur(tur, 3);
        Assert.IsType(beklenen, mudahale);
        Assert.Equal(aciklama, mudahale.Aciklama);
        Assert.Equal(3, mudahale.ParselId);
    }

    [Fact]
    public void Onizleme_kaydetmeden_sonucu_hesaplar()
    {
        var once = _servis.Durumlar()[0];
        var sulama = Mudahale.Olustur(OlcumTuru.Nem, once.Parsel.Id);
        sulama.Miktar = 500; // %5 nem

        double sonra = _servis.Onizle(sulama).Nem;

        Assert.Equal(Math.Min(100, Math.Round(once.Olcum.Nem + 5, 2)), sonra, 2);
        Assert.Equal(once.Olcum.Nem, _servis.Durumlar()[0].Olcum.Nem);
        Assert.Empty(_servis.Mudahaleler(once.Parsel.Id));
    }

    [Fact]
    public void Miktari_girilmemis_mudahale_uygulanmaz() =>
        Assert.Throws<ArgumentException>(() => _servis.Uygula(Mudahale.Olustur(OlcumTuru.Azot, 1)));

    [Fact]
    public void Gozlem_kaydet_ekler_ve_gunceller()
    {
        var gozlem = new Gozlem { ParselId = 2, Aciklama = "Budama yapıldı" };
        _servis.GozlemKaydet(gozlem);
        gozlem.Aciklama = "Budama ve ilaçlama yapıldı";
        _servis.GozlemKaydet(gozlem);

        Assert.Equal("Budama ve ilaçlama yapıldı", Assert.Single(_servis.Gozlemler(2)).Aciklama);
    }

    [Fact]
    public void Mudahale_gecmisten_silinir()
    {
        var takviye = Mudahale.Olustur(OlcumTuru.Potasyum, 4);
        takviye.Miktar = 100;
        _servis.Uygula(takviye);

        _servis.MudahaleSil(Assert.Single(_servis.Mudahaleler(4)).Id);
        Assert.Empty(_servis.Mudahaleler(4));
    }
    [Fact]
    public void Toplu_sulama_ihtiyaci_olan_tum_parselleri_ideale_getirir()
    {
        _servis.Hava = HavaDurumu.Kuraklik;
        for (int i = 0; i < 30; i++) _servis.Ilerlet(); // tarlayı kurut

        var oneriler = _servis.TopluOneriler(OlcumTuru.Nem);
        Assert.NotEmpty(oneriler);

        Assert.Equal(oneriler.Count, _servis.TopluUygula(oneriler));
        Assert.Empty(_servis.TopluOneriler(OlcumTuru.Nem));
        Assert.All(oneriler, m => Assert.Single(_servis.Mudahaleler(m.ParselId)));
    }

    [Fact]
    public void Toplu_uygulama_bos_listeyi_reddeder() =>
        Assert.Throws<ArgumentException>(() => _servis.TopluUygula([]));

    [Fact]
    public void Yapilacaklar_her_uyariyi_bir_kez_ve_kritik_once_listeler()
    {
        _servis.Hava = HavaDurumu.Kuraklik;
        for (int i = 0; i < 30; i++) _servis.Ilerlet();

        var isler = _servis.Yapilacaklar();
        var sulama = Assert.Single(isler, y => y.Tur == OlcumTuru.Nem && y.Uygulanabilir);
        Assert.Equal(_servis.TopluOneriler(OlcumTuru.Nem).Count, sulama.Parseller.Count);
        Assert.All(isler.Where(y => y.Tur == OlcumTuru.PH), y => Assert.False(y.Uygulanabilir));

        // Her (parsel, tür) uyarısı listede tam olarak bir işte görünür.
        var listedekiler = isler.SelectMany(y => y.Parseller.Select(n => (n, y.Tur))).ToList();
        var uyarilar = _servis.Durumlar().SelectMany(d => d.Uyarilar).Select(u => (u.ParselNumara, u.Tur)).ToList();
        Assert.Equal(listedekiler.Count, listedekiler.Distinct().Count());
        Assert.Equal(uyarilar.OrderBy(x => x).ToList(), listedekiler.OrderBy(x => x).ToList());

        var seviyeler = isler.Select(y => y.Seviye).ToList();
        Assert.Equal(seviyeler.OrderByDescending(s => s).ToList(), seviyeler);
    }
}
