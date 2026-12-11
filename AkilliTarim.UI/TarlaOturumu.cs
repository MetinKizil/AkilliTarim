using System.Net.Http;
using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.Core.YapayZeka;

namespace AkilliTarim.UI;

/// <summary>Sol menüdeki sayfalar.</summary>
public enum SayfaAdi { Bugun, Tarla, Islemler, Gecmis, Notlar, Danisman, Raporlar, Ayarlar }

/// <summary>
/// Sayfaların paylaştığı durum: son ölçümler, seçili parsel, toplu işlem ve son yapay zekâ analizi.
/// Bir sayfa durumu değiştirdiğinde olay yayınlanır, diğer sayfalar kendini günceller (gözlemci deseni).
/// </summary>
public sealed class TarlaOturumu(TarlaServisi servis)
{
    public const int AnalizGecerlilikDakika = 15;

    // Uygulama boyunca tek HttpClient kullanılır (her istekte yenisini açmak bağlantıları tüketir).
    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(60) };
    private CancellationTokenSource? _analizIptal;
    private bool _otomatikOlcum = true;

    public TarlaServisi Servis { get; } = servis;
    public List<ParselDurumu> Durumlar { get; private set; } = [];
    public List<ParametreAraligi> Araliklar { get; private set; } = [];
    public List<Yapilacak> Yapilacaklar { get; private set; } = [];
    public int? SeciliParselId { get; private set; }
    public ParselDurumu? SeciliDurum => Durumlar.FirstOrDefault(d => d.Parsel.Id == SeciliParselId);
    public DateTime SonOlcum => Durumlar.Count == 0 ? DateTime.Now : Durumlar.Max(d => d.Olcum.Zaman);
    public int OrtalamaVerim => Durumlar.Count == 0 ? 0 : (int)Math.Round(Durumlar.Average(d => d.VerimPuani));

    public TopluIslem? Toplu { get; private set; }

    public AnalizSonucu? SonAnaliz { get; private set; }
    public DateTime SonAnalizZamani { get; private set; }
    public bool AnalizSuruyor => _analizIptal != null;
    public bool AnalizGuncel => SonAnaliz != null && DateTime.Now - SonAnalizZamani < TimeSpan.FromMinutes(AnalizGecerlilikDakika);

    public bool OtomatikOlcum
    {
        get => _otomatikOlcum;
        set { _otomatikOlcum = value; AyarDegisti?.Invoke(); }
    }

    public event Action? Yenilendi;
    public event Action? OlcumAlindi;
    public event Action? SecimDegisti;
    public event Action? TopluDegisti;
    public event Action? AnalizDegisti;
    public event Action? AyarDegisti;
    public event Action<SayfaAdi>? GitIstendi;
    public event Action<string>? Bildirim;

    // ---------- Veri ----------

    public void Yenile()
    {
        Araliklar = Servis.Araliklar();
        Durumlar = Servis.Durumlar();
        Yapilacaklar = Servis.Yapilacaklar();
        if (Toplu is { } toplu) TopluBaslat(toplu.Tur, secimiKoru: true);
        Yenilendi?.Invoke();
    }

    /// <summary>Sensörlerden yeni ölçüm alır.</summary>
    public void Olc()
    {
        Servis.Ilerlet();
        Yenile();
        OlcumAlindi?.Invoke();
    }

    public void HavaAyarla(HavaDurumu hava)
    {
        Servis.Hava = hava;
        AyarDegisti?.Invoke();
    }

    /// <summary>Parseli seçer. Toplu işlem açıksa tıklanan parselin işaretini de değiştirir.</summary>
    public void ParselSec(int? parselId)
    {
        if (Toplu != null && parselId is { } id && Toplu.Oneriler.ContainsKey(id))
        {
            if (!Toplu.Secili.Remove(id)) Toplu.Secili.Add(id);
            TopluDegisti?.Invoke();
        }
        SeciliParselId = parselId;
        SecimDegisti?.Invoke();
    }

    public void Git(SayfaAdi sayfa) => GitIstendi?.Invoke(sayfa);
    public void Bildir(string mesaj) => Bildirim?.Invoke(mesaj);

    // ---------- Toplu sulama / takviye ----------

    /// <summary>
    /// Toplu işlem modunu açar: bu işleme ihtiyacı olan tüm parseller önerilen miktarla işaretlenir.
    /// secimiKoru: yeni ölçümden sonra kullanıcının kaldırdığı işaretler geri gelmesin.
    /// </summary>
    public void TopluBaslat(OlcumTuru tur, bool secimiKoru = false)
    {
        var oneriler = Servis.TopluOneriler(tur).ToDictionary(m => m.ParselId);
        var secili = secimiKoru && Toplu is { } eski && eski.Tur == tur
            ? oneriler.Keys.Where(id => eski.Secili.Contains(id) || !eski.Oneriler.ContainsKey(id)).ToHashSet()
            : oneriler.Keys.ToHashSet();
        Toplu = new TopluIslem(tur, oneriler, secili);
        TopluDegisti?.Invoke();
    }

    public void TopluBitir()
    {
        if (Toplu == null) return;
        Toplu = null;
        TopluDegisti?.Invoke();
    }

    /// <summary>İşaretli parsellere toplu işlemi uygular ve modu kapatır. Uygulanan parsel sayısını döner.</summary>
    public int TopluUygula()
    {
        if (Toplu is not { } toplu) return 0;
        int sayi = Servis.TopluUygula(toplu.Secilenler);
        Toplu = null;
        TopluDegisti?.Invoke();
        Yenile();
        Bildir($"{sayi} parsele {Gosterim.IslemAdi(toplu.Tur).ToLower()} uygulandı ({DateTime.Now:HH:mm}).");
        return sayi;
    }

    // ---------- Yapay zekâ ----------

    /// <summary>Danışmanın türü: Gemini anahtarı yoksa kural tabanlı danışman kullanılır.</summary>
    public bool GeminiVar => DanismanFabrikasi.Olustur(Istemci, Araliklar) is not KuralDanismani;

    /// <summary>
    /// Tarlayı analiz eder. İstek arka planda çalışır, arayüz donmaz. Yeni analiz istenirse eskisi iptal edilir.
    /// Başarılı sonuç saklanır ve rapora eklenebilir.
    /// </summary>
    public async Task<AnalizSonucu> AnalizEtAsync()
    {
        _analizIptal?.Cancel();
        var iptal = new CancellationTokenSource();
        _analizIptal = iptal;
        AnalizDegisti?.Invoke();
        try
        {
            var danisman = DanismanFabrikasi.Olustur(Istemci, Araliklar);
            var sonuc = await Servis.AnalizEtAsync(danisman, iptal.Token);
            iptal.Token.ThrowIfCancellationRequested();
            SonAnaliz = sonuc;
            SonAnalizZamani = DateTime.Now;
            return sonuc;
        }
        finally
        {
            if (_analizIptal == iptal) _analizIptal = null;
            AnalizDegisti?.Invoke();
        }
    }

    public void AnaliziIptalEt() => _analizIptal?.Cancel();
}

/// <summary>Açık olan toplu işlem: önerilen müdahaleler ve kullanıcının işaretli bıraktığı parseller.</summary>
public sealed class TopluIslem(OlcumTuru tur, Dictionary<int, Mudahale> oneriler, HashSet<int> secili)
{
    public OlcumTuru Tur { get; } = tur;
    public Dictionary<int, Mudahale> Oneriler { get; } = oneriler;
    public HashSet<int> Secili { get; } = secili;
    public List<Mudahale> Secilenler => Secili.Select(id => Oneriler[id]).OrderBy(m => m.ParselId).ToList();
}
