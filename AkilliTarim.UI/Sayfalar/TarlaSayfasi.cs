using AkilliTarim.Core.Modeller;
using AkilliTarim.UI.Formlar;
using AkilliTarim.UI.Kontroller;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>Tarlanın 2B ve 3B görünümü; sağda seçili parselin ölçümleri, grafiği ve tek parsel işlemleri.</summary>
public class TarlaSayfasi : Sayfa
{
    private readonly TarlaHaritasi _harita2B = new() { Dock = DockStyle.Fill };
    private readonly TarlaHaritasi3B _harita3B = new() { Dock = DockStyle.Fill };

    private readonly LabelControl _parselBasligi = Tasarim.Etiket(html: true);
    private readonly LabelControl _parselOzeti = Tasarim.Aciklama();
    private readonly FlowLayoutPanel _islemler;
    private readonly GridControl _olcumTablosu = new() { Dock = DockStyle.Fill };
    private readonly GridView _olcumGorunumu;
    private readonly ParselGrafigi _grafik = new() { Dock = DockStyle.Fill };

    public TarlaSayfasi(TarlaOturumu oturum)
        : base(oturum, "Tarla", "Bir parsele tıklayın: ölçümleri, grafiği ve tek parsel işlemleri sağda açılır. 3B görünümü fareyle döndürebilirsiniz.")
    {
        _olcumGorunumu = Tasarim.TabloKur(_olcumTablosu, "Parsel seçilmedi.");
        _islemler = Tasarim.DugmeSiras(false,
            Tasarim.Dugme("Sula", Simgeler.Damla, () => MudahaleAc(OlcumTuru.Nem)),
            Tasarim.Dugme("Takviye yap", Simgeler.Filiz, () => MudahaleAc(OnerilenMineral())),
            Tasarim.Dugme("Not ekle", Simgeler.Ekle, NotEkle),
            Tasarim.Dugme("Düzenle", Simgeler.Kalem, ParseliDuzenle));

        // Sol: 2B / 3B sekmeleri
        var sifirla = Tasarim.Dugme("Görünümü sıfırla", Simgeler.Kup, _harita3B.GorunumuSifirla);
        var sifirlaSatiri = Tasarim.DugmeSiras(true, sifirla);
        sifirlaSatiri.Dock = DockStyle.Bottom;
        sifirlaSatiri.Padding = Tasarim.P(0, 8, 8, 8);
        var sayfa2B = new XtraTabPage { Text = "Harita (2B)" };
        sayfa2B.Controls.Add(_harita2B);
        var sayfa3B = new XtraTabPage { Text = "Tarla (3B)" };
        sayfa3B.Controls.Add(_harita3B);
        sayfa3B.Controls.Add(sifirlaSatiri);
        var sekmeler = new XtraTabControl { Dock = DockStyle.Fill };
        sekmeler.TabPages.AddRange([sayfa2B, sayfa3B]);

        var sol = Tasarim.Panel();
        sol.Dock = DockStyle.Fill;
        sol.Controls.Add(sekmeler);
        sol.Controls.Add(Tasarim.Bosluk(Tasarim.OgeArasi));
        sol.Controls.Add(new TopluCubugu(Oturum));

        // Sağ: parsel detayı
        var detaySekmeleri = new XtraTabControl();
        var olcumler = new XtraTabPage { Text = "Ölçümler" };
        olcumler.Controls.Add(_olcumTablosu);
        var grafik = new XtraTabPage { Text = "Grafik" };
        grafik.Controls.Add(_grafik);
        detaySekmeleri.TabPages.AddRange([olcumler, grafik]);

        var sag = Tasarim.Panel();
        sag.Dock = DockStyle.Right;
        sag.Width = Tasarim.P(560);
        Tasarim.Diz(sag, detaySekmeleri, _parselBasligi, Tasarim.Bosluk(4), _parselOzeti, Tasarim.Bosluk(12), _islemler, Tasarim.Bosluk(16));

        Icerik.Controls.Add(sol);
        Icerik.Controls.Add(Tasarim.Bosluk(Tasarim.BolumArasi + 4, DockStyle.Right));
        Icerik.Controls.Add(sag);

        HaritaBagla(_harita2B);
        HaritaBagla(_harita3B);
        Oturum.Yenilendi += DetayiGoster;
        Oturum.SecimDegisti += DetayiGoster;

        _olcumGorunumu.DoubleClick += (_, _) =>
        {
            if (_olcumGorunumu.GetFocusedRow() is DetaySatiri satir) MudahaleAc(satir.Tur);
        };
        _olcumGorunumu.CustomDrawCell += (_, e) =>
        {
            if (_olcumGorunumu.GetRow(e.RowHandle) is not DetaySatiri satir) return;
            if (e.Column.FieldName == nameof(DetaySatiri.Konum)) Tasarim.OlcekCiz(e, satir.Konum, satir.Seviye);
            else if (e.Column.FieldName == nameof(DetaySatiri.Durum)) Tasarim.SeviyeCiz(e, Gosterim.SeviyeRengi(satir.Seviye), satir.Durum);
        };
    }

    private void DetayiGoster()
    {
        var durum = Oturum.SeciliDurum;
        _islemler.Enabled = durum != null;
        if (durum == null)
        {
            _parselBasligi.Text = "<size=+6><b>Parsel seçilmedi</b></size>";
            _parselOzeti.Text = "Ayrıntıları görmek için haritada bir parsele tıklayın.";
            _olcumTablosu.DataSource = null;
            _grafik.Goster(Oturum.Servis, null, Oturum.Araliklar);
            return;
        }

        var olcum = durum.Olcum;
        _parselBasligi.Text = $"<size=+6><b>Parsel {durum.Parsel.Numara}</b></size>     " +
                              $"<size=+6><b><color={Gosterim.Hex(Gosterim.PuanRengi(durum.VerimPuani))}>{durum.VerimPuani}</color></b></size>" +
                              $"<color={Gosterim.Hex(Tasarim.Ikincil)}> / 100 verim puanı</color>";
        _parselOzeti.Text = $"{durum.Parsel.AgacSayisi} zeytin ağacı   ·   Son ölçüm {olcum.Zaman:dd.MM.yyyy HH:mm}<br>" +
                            (durum.Uyarilar.Count == 0 ? "Tüm değerler ideal aralıkta." : $"Sorunlu: {Gosterim.Eksikler(durum)}");

        _olcumTablosu.DataSource = Oturum.Araliklar.Select(a =>
        {
            double deger = olcum.DegerAl(a.Tur);
            var uyari = durum.Uyarilar.FirstOrDefault(u => u.Tur == a.Tur);
            string durumYazisi = uyari == null ? "İdeal"
                : $"{(deger < a.Min ? "Düşük" : "Yüksek")} ({Gosterim.Seviye(uyari.Seviye).ToLower()})";
            return new DetaySatiri(Gosterim.Baslik(a.Tur), $"{deger:0.##} {a.Birim}".Trim(),
                $"{a.Min:0.##} - {a.Max:0.##} {a.Birim}".Trim(), (deger - a.Min) / a.Genislik, durumYazisi, uyari?.Seviye, a.Tur);
        }).ToList();
        _grafik.Goster(Oturum.Servis, durum.Parsel.Id, Oturum.Araliklar);
    }

    /// <summary>Parselde eksik olan ilk minerali, yoksa azotu döner.</summary>
    private OlcumTuru OnerilenMineral() =>
        Oturum.SeciliDurum?.Uyarilar.Select(u => u.Tur).FirstOrDefault(t => t is not (OlcumTuru.Nem or OlcumTuru.PH)) is { } tur and not OlcumTuru.Nem
            ? tur
            : OlcumTuru.Azot;

    private void MudahaleAc(OlcumTuru tur)
    {
        if (Oturum.SeciliDurum is not { } durum) return;
        if (tur == OlcumTuru.PH)
        {
            Bilgi("pH düzeltmesi (kireç veya kükürt) uzaktan yapılamıyor. Sahada uygulayıp saha notu olarak kaydedebilirsiniz.", "pH");
            return;
        }
        PencereAc(() => new MudahaleFormu(Oturum.Servis, durum, Oturum.Araliklar, tur));
    }

    private void NotEkle()
    {
        if (Oturum.SeciliDurum is { } durum)
            PencereAc(() => new GozlemFormu(Oturum.Servis, new Gozlem { ParselId = durum.Parsel.Id }, durum.Parsel.Numara));
    }

    private void ParseliDuzenle()
    {
        if (Oturum.SeciliDurum is { } durum) PencereAc(() => new ParselFormu(Oturum.Servis, durum.Parsel));
    }
}
