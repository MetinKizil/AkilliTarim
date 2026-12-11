using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using AkilliTarim.Core.YapayZeka;
using static AkilliTarim.Core.YapayZeka.MetinBicimlendirici;
using AkilliTarim.UI.Kontroller;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>
/// Açılış sayfası: tarlanın tek cümlelik durumu, harita, bugün yapılacak işler (her biri kendi düğmesiyle)
/// ve yapay zekâ danışmanının son önerisi.
/// </summary>
public class BugunSayfasi : Sayfa
{
    private const int EnFazlaParselYazisi = 5;

    private readonly TarlaHaritasi _harita = new();
    private readonly XtraScrollableControl _isler = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _secimYazisi = Tasarim.Etiket(html: true);
    private readonly SimpleButton _ayrintilar;

    private readonly Kart _danisman = new() { Dock = DockStyle.Bottom, Zemin = Tasarim.YumusakZemin };
    private readonly LabelControl _danismanYazisi = Tasarim.Etiket(html: true);
    private readonly SimpleButton _analizEt;
    private readonly SimpleButton _tamaminiOku;
    private string? _analizHatasi;

    public BugunSayfasi(TarlaOturumu oturum) : base(oturum, "Bugün", "")
    {
        BaslikDugmeleri.Controls.Add(Tasarim.Dugme("Rapor al", Simgeler.MenuRapor, () => Oturum.Git(SayfaAdi.Raporlar)));
        BaslikDugmeleri.Controls.Add(Tasarim.Dugme("Şimdi ölç", Simgeler.Yenile, Olc));

        _ayrintilar = Tasarim.Dugme("Ayrıntılar", null, () => Oturum.Git(SayfaAdi.Tarla));
        _analizEt = Tasarim.Dugme("Tarlayı analiz et", Simgeler.Yildiz, AnalizEt);
        _tamaminiOku = Tasarim.Dugme("Tamamını oku", null, () => Oturum.Git(SayfaAdi.Danisman));

        // Sağ sütun: yapılacaklar ve danışman
        var sag = Tasarim.Panel();
        sag.Dock = DockStyle.Right;
        sag.Width = Tasarim.P(360);
        DanismanKartiKur();
        sag.Controls.Add(_isler);
        sag.Controls.Add(Tasarim.Bosluk(Tasarim.OgeArasi));
        sag.Controls.Add(Tasarim.BolumBasligi("Yapılacaklar"));
        sag.Controls.Add(Tasarim.Bosluk(Tasarim.BolumArasi, DockStyle.Bottom));
        sag.Controls.Add(_danisman);

        // Sol: toplu işlem çubuğu, harita, seçili parsel satırı
        var secimSatiri = Tasarim.Panel();
        secimSatiri.Dock = DockStyle.Bottom;
        secimSatiri.Height = Tasarim.P(46);
        secimSatiri.Padding = Tasarim.P(0, 10, 0, 0);
        _secimYazisi.Dock = DockStyle.Left;
        _secimYazisi.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        _secimYazisi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _ayrintilar.Dock = DockStyle.Left;
        secimSatiri.Controls.Add(_ayrintilar);
        secimSatiri.Controls.Add(Tasarim.Bosluk(16, DockStyle.Left));
        secimSatiri.Controls.Add(_secimYazisi);

        var sol = Tasarim.Panel();
        sol.Dock = DockStyle.Fill;
        _harita.Dock = DockStyle.Fill;
        sol.Controls.Add(_harita);
        sol.Controls.Add(new TopluCubugu(Oturum));
        sol.Controls.Add(secimSatiri);

        Icerik.Controls.Add(sol);
        Icerik.Controls.Add(Tasarim.Bosluk(Tasarim.BolumArasi + 4, DockStyle.Right));
        Icerik.Controls.Add(sag);

        HaritaBagla(_harita);
        Oturum.Yenilendi += () => { OzetiYaz(); IsleriYaz(); SecimiYaz(); };
        Oturum.SecimDegisti += SecimiYaz;
        Oturum.AyarDegisti += OzetiYaz;
        Oturum.AnalizDegisti += DanismaniYaz;
    }

    // ---------- Başlık ----------

    private void OzetiYaz()
    {
        if (Oturum.Durumlar.Count == 0) return;
        int saat = DateTime.Now.Hour;
        string selam = saat is >= 5 and < 12 ? "Günaydın" : saat is >= 12 and < 18 ? "İyi günler" : "İyi akşamlar";
        int isSayisi = Oturum.Yapilacaklar.Count;
        bool kritik = Oturum.Yapilacaklar.Any(y => y.Seviye == UyariSeviyesi.Kritik);
        int ortalama = Oturum.OrtalamaVerim;

        string durum = kritik ? "Acil ilgi bekleyen parseller var."
            : isSayisi == 0 ? "Tarlanız iyi durumda, bugün iş yok."
            : ortalama >= 80 ? "Tarlanız genel olarak iyi."
            : "Tarlanızın bakıma ihtiyacı var.";
        Baslik.Text = $"{selam}. {durum}";
        AltBaslik.Text = $"Ortalama verim {ortalama}   ·   {isSayisi} iş bekliyor   ·   " +
                         $"Hava {Gosterim.Hava(Oturum.Servis.Hava).ToLower()}   ·   Son ölçüm {Oturum.SonOlcum:HH:mm}";
    }

    private void Olc()
    {
        try { Oturum.Olc(); }
        catch (Exception hata) { Hata($"Ölçüm alınamadı: {hata.Message}"); }
    }

    // ---------- Yapılacaklar ----------

    private void IsleriYaz()
    {
        _isler.SuspendLayout();
        foreach (Control eski in _isler.Controls.Cast<Control>().ToList()) eski.Dispose();

        var kartlar = new List<Control>();
        if (Oturum.Yapilacaklar.Count == 0)
            kartlar.Add(Kart.Is(Simgeler.Tamam, "Bugün yapılacak iş yok", "Tüm parseller ideal aralıkta.", null, null));
        foreach (var y in Oturum.Yapilacaklar)
        {
            kartlar.Add(IsKarti(y));
            kartlar.Add(Tasarim.Bosluk(Tasarim.OgeArasi));
        }
        Tasarim.Diz(_isler, null, [.. kartlar]);
        _isler.ResumeLayout();
    }

    private Kart IsKarti(Yapilacak y)
    {
        string parseller = "Parsel " + string.Join(", ", y.Parseller.Take(EnFazlaParselYazisi)) +
                           (y.Parseller.Count > EnFazlaParselYazisi ? $" ve {y.Parseller.Count - EnFazlaParselYazisi} parsel daha" : "");
        string kritik = y.Seviye == UyariSeviyesi.Kritik ? $"<color={Gosterim.Hex(Tasarim.Tehlike)}>Kritik</color>  ·  " : "";

        if (y.Uygulanabilir)
        {
            string birim = y.Oneriler[0].Birim;
            string baslik = y.Tur == OlcumTuru.Nem
                ? $"{y.Parseller.Count} parsel sulanmalı"
                : $"{y.Parseller.Count} parsele {TarlaAnalizcisi.Ad(y.Tur)} takviyesi";
            return Kart.Is(y.Tur == OlcumTuru.Nem ? Simgeler.Damla : Simgeler.Filiz, baslik,
                $"{kritik}Toplam {y.ToplamMiktar:n0} {birim}  ·  {parseller}",
                y.Tur == OlcumTuru.Nem ? "Sula" : "Uygula", () => Oturum.TopluBaslat(y.Tur), birincil: y.Seviye == UyariSeviyesi.Kritik);
        }

        string ad = y.Tur == OlcumTuru.PH ? "pH" : char.ToUpper(TarlaAnalizcisi.Ad(y.Tur)[0]) + TarlaAnalizcisi.Ad(y.Tur)[1..];
        string sorun = y.Tur == OlcumTuru.PH ? $"pH {(y.Yuksek ? "yüksek" : "düşük")}" : $"{ad} {(y.Yuksek ? "fazla" : "düşük")}";
        string oneri = y.Tur switch
        {
            OlcumTuru.PH => y.Yuksek ? "Kükürt gerekebilir, sahada kontrol edin" : "Kireç gerekebilir, sahada kontrol edin",
            OlcumTuru.Nem => "Sulamayı durdurun, drenajı kontrol edin",
            _ => "Bir süre takviye yapmayın"
        };
        return Kart.Is(Simgeler.Uyari, $"{sorun}: {parseller.ToLower()}", $"{kritik}{oneri}", "Göster", () =>
        {
            int numara = y.Parseller[0];
            Oturum.ParselSec(Oturum.Durumlar.FirstOrDefault(d => d.Parsel.Numara == numara)?.Parsel.Id);
            Oturum.Git(SayfaAdi.Tarla);
        });
    }

    // ---------- Seçili parsel ----------

    private void SecimiYaz()
    {
        string gri = Gosterim.Hex(Tasarim.Ikincil);
        if (Oturum.SeciliDurum is not { } durum)
        {
            _secimYazisi.Text = $"<color={gri}>Bir parsele tıklayın. Renk verim puanını gösterir: yeşil iyi, hardal orta, kiremit kötü.</color>";
            _ayrintilar.Visible = false;
            return;
        }
        string sorun = durum.Uyarilar.Count == 0 ? "tüm değerler ideal" : $"sorunlu: {Gosterim.Eksikler(durum)}";
        _secimYazisi.Text = $"<b>Parsel {durum.Parsel.Numara}</b>   ·   verim " +
                            $"<b><color={Gosterim.Hex(Gosterim.PuanRengi(durum.VerimPuani))}>{durum.VerimPuani}</color></b>" +
                            $"   ·   <color={gri}>{sorun}</color>";
        _ayrintilar.Visible = true;
    }

    // ---------- Danışman ----------

    private void DanismanKartiKur()
    {
        var baslik = Tasarim.Etiket("Tarım danışmanı", 10.5f, kalin: true);
        baslik.ImageOptions.SvgImage = Simgeler.Mesaj;
        baslik.ImageOptions.SvgImageSize = new Size(Tasarim.P(18), Tasarim.P(18));
        baslik.ImageAlignToText = ImageAlignToText.LeftCenter;
        baslik.BackColor = _danismanYazisi.BackColor = Color.Transparent;
        _danismanYazisi.Padding = Tasarim.P(0, 6, 0, 10);
        var dugmeler = Tasarim.DugmeSiras(false, _analizEt, _tamaminiOku);
        Tasarim.Diz(_danisman, null, baslik, _danismanYazisi, dugmeler);
        _danisman.Padding = Tasarim.P(14, 12, 14, 14);
        _danisman.Layout += (_, _) => _danisman.Height = dugmeler.Bottom + _danisman.Padding.Bottom;
        DanismaniYaz();
    }

    private async void AnalizEt()
    {
        _analizHatasi = null;
        try { await Oturum.AnalizEtAsync(); }
        catch (OperationCanceledException) { }
        catch (Exception hata) { _analizHatasi = hata.Message; DanismaniYaz(); }
    }

    private void DanismaniYaz()
    {
        string gri = Gosterim.Hex(Tasarim.Ikincil);
        _analizEt.Enabled = !Oturum.AnalizSuruyor;
        _tamaminiOku.Visible = Oturum.SonAnaliz != null;
        _analizEt.Text = Oturum.SonAnaliz == null ? "Tarlayı analiz et" : "Yeniden analiz et";

        if (Oturum.AnalizSuruyor)
            _danismanYazisi.Text = $"<color={gri}>Danışman son ölçümleri ve saha notlarını inceliyor...</color>";
        else if (_analizHatasi != null)
            _danismanYazisi.Text = $"<color={Gosterim.Hex(Tasarim.Tehlike)}>Analiz yapılamadı: {_analizHatasi}</color>";
        else if (Oturum.SonAnaliz is { } analiz)
            _danismanYazisi.Text = $"<color={gri}>Son analiz {Oturum.SonAnalizZamani:HH:mm}:</color> {Ozet(analiz.Metin)}";
        else
            _danismanYazisi.Text = $"<color={gri}>Danışman son ölçümlere ve saha notlarına bakıp ne yapmanız gerektiğini önceliğe göre sıralar.</color>";
    }

    /// <summary>Analizin kısa özeti: "Öneri" bölümünün ilk cümleleri, yoksa ilk paragraf.</summary>
    private static string Ozet(string metin, int enUzun = 220)
    {
        var paragraflar = MetinBicimlendirici.Paragraflar(metin);
        int oneri = paragraflar.FindIndex(p => p.Tur == ParagrafTuru.Baslik && p.DuzMetin.Contains("öneri", StringComparison.CurrentCultureIgnoreCase));
        var aday = paragraflar.Skip(oneri + 1).FirstOrDefault(p => p.Tur != ParagrafTuru.Baslik)
                   ?? paragraflar.FirstOrDefault(p => p.Tur != ParagrafTuru.Baslik);
        string ozet = aday?.DuzMetin ?? "";
        if (ozet.Length > enUzun) ozet = ozet[..ozet[..enUzun].LastIndexOf(' ')] + "...";
        return ozet.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }
}
