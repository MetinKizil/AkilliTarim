using System.Net;
using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.Core.YapayZeka;
using AkilliTarim.Data;
using Microsoft.Data.Sqlite;

namespace AkilliTarim.Tests;

public class CrudVeYapayZekaTestleri : IDisposable
{
    private readonly string _dosya = Path.Combine(Path.GetTempPath(), $"tarim-test-{Guid.NewGuid():N}.db");
    private readonly EfTarlaDeposu _depo;
    private readonly List<ParselDurumu> _durumlar;

    public CrudVeYapayZekaTestleri()
    {
        var secenekler = VeritabaniKurucu.Secenekler(_dosya);
        VeritabaniKurucu.Hazirla(secenekler, new Random(1));
        _depo = new EfTarlaDeposu(secenekler);
        _durumlar = new TarlaServisi(_depo, new SimuleSensor(new Random(2))).Durumlar();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_dosya);
    }

    [Fact]
    public void Gozlem_eklenir_listelenir_guncellenir_silinir()
    {
        _depo.GozlemEkle(new Gozlem { ParselId = 5, Aciklama = "Yapraklarda sararma" });
        var gozlem = Assert.Single(_depo.Gozlemler(5));

        gozlem.Aciklama = "Sararma geçti";
        _depo.GozlemGuncelle(gozlem);
        Assert.Equal("Sararma geçti", Assert.Single(_depo.Gozlemler()).Aciklama);

        _depo.GozlemSil(gozlem.Id);
        Assert.Empty(_depo.Gozlemler());
    }

    [Fact]
    public void Parsel_ve_aralik_guncellenir()
    {
        var parsel = _depo.Parseller()[0];
        parsel.AgacSayisi = 30;
        _depo.ParselGuncelle(parsel);

        var aralik = _depo.Araliklar()[0];
        aralik.SinirlariAyarla(20, 35);
        _depo.AralikGuncelle(aralik);

        Assert.Equal(30, _depo.Parseller()[0].AgacSayisi);
        Assert.Equal(35, _depo.Araliklar()[0].Max);
    }

    [Fact]
    public void Bos_gozlem_reddedilir() => Assert.Throws<ArgumentException>(() => new Gozlem { Aciklama = "  " });

    [Fact]
    public async Task Gemini_yaniti_okunur()
    {
        const string yanit = """{"steps":[{"type":"thought"},{"type":"model_output","content":[{"type":"text","text":"Parsel 5 sulanmalı."}]}]}""";
        var sonuc = await Danisman(HttpStatusCode.OK, yanit).AnalizEtAsync(_durumlar, []);
        Assert.Equal("Parsel 5 sulanmalı.", sonuc.Metin);
        Assert.StartsWith("Gemini", sonuc.Kaynak);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "{}")]
    [InlineData(HttpStatusCode.OK, "bozuk yanıt")]
    [InlineData(HttpStatusCode.OK, "{}")]
    public async Task Gemini_hatasinda_kural_analizine_gecilir(HttpStatusCode kod, string yanit)
    {
        var danisman = new YedekliDanisman(Danisman(kod, yanit), new KuralDanismani());
        var sonuc = await danisman.AnalizEtAsync(_durumlar, []);
        Assert.StartsWith("Kural tabanlı", sonuc.Kaynak);
        Assert.Contains("verim puanı", sonuc.Metin);
    }

    private GeminiDanismani Danisman(HttpStatusCode kod, string yanit) =>
        new(new HttpClient(new SahteSunucu(kod, yanit)), "test-anahtari", _depo.Araliklar());

    private class SahteSunucu(HttpStatusCode kod, string yanit) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal) =>
            Task.FromResult(new HttpResponseMessage(kod) { Content = new StringContent(yanit) });
    }
}

public class MetinBicimlendiriciTestleri
{
    [Fact]
    public void Markdown_basliklari_maddeleri_ve_kalini_html_yapar()
    {
        string html = AkilliTarim.Core.YapayZeka.MetinBicimlendirici.Html("## Genel durum\n- **Parsel 4** sulanmalı\n- Azot düşük\nSon satır");

        Assert.Contains("Genel durum</p>", html);
        Assert.Contains("<ul><li><b>Parsel 4</b> sulanmalı</li><li>Azot düşük</li></ul>", html);
        Assert.Contains("<p>Son satır</p>", html);
    }

    [Fact]
    public void Tamami_kalin_madde_baslik_olur()
    {
        string html = AkilliTarim.Core.YapayZeka.MetinBicimlendirici.Html("* **Genel Durum:**\n* **1. Öncelik (Parsel 26):** pH yüksek");

        Assert.Contains("'>Genel Durum</p>", html);
        Assert.Contains("<li><b>1. Öncelik (Parsel 26):</b> pH yüksek</li>", html);
    }

    [Fact]
    public void Yanittaki_html_etiketleri_kacislanir()
    {
        string html = AkilliTarim.Core.YapayZeka.MetinBicimlendirici.Html("<script>alert(1)</script>");
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }
}
