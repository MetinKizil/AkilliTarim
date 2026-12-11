using AkilliTarim.UI.Formlar;
using AkilliTarim.UI.Kontroller;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>
/// Sol menüden açılan her sayfanın temeli: üstte başlık ve açıklama, altında sayfanın içeriği.
/// Ortak işler (pencere açma, onay sorma, hata gösterme, haritayı oturuma bağlama) burada bir kez yazılır.
/// </summary>
public abstract class Sayfa : XtraUserControl
{
    protected TarlaOturumu Oturum { get; }
    protected LabelControl Baslik { get; }
    protected LabelControl AltBaslik { get; }

    /// <summary>Başlığın sağındaki düğmeler için yer.</summary>
    protected FlowLayoutPanel BaslikDugmeleri { get; } = Tasarim.DugmeSiras(sagaYasli: true);

    /// <summary>Sayfa içeriğinin ekleneceği alan.</summary>
    protected PanelControl Icerik { get; } = Tasarim.Panel();

    protected Sayfa(TarlaOturumu oturum, string baslik, string aciklama)
    {
        Oturum = oturum;
        Dock = DockStyle.Fill;
        Padding = Tasarim.P(Tasarim.SayfaKenari, 18, Tasarim.SayfaKenari, Tasarim.SayfaKenari);

        Baslik = Tasarim.SayfaBasligi(baslik);
        AltBaslik = Tasarim.Aciklama(aciklama);
        BaslikDugmeleri.Dock = DockStyle.Right;
        BaslikDugmeleri.ControlAdded += (_, e) => e.Control!.Margin = Tasarim.P(Tasarim.OgeArasi, 0, 0, 0);

        var yazilar = Tasarim.Panel();
        yazilar.Dock = DockStyle.Fill;
        Tasarim.Diz(yazilar, null, Baslik, Tasarim.Bosluk(2), AltBaslik);

        var ust = Tasarim.Panel();
        ust.Dock = DockStyle.Top;
        ust.Height = Tasarim.P(64);
        ust.Controls.Add(yazilar);
        ust.Controls.Add(BaslikDugmeleri);

        Tasarim.Diz(this, Icerik, ust, Tasarim.Bosluk(Tasarim.BolumArasi - 4));
    }

    /// <summary>Sayfa her gösterildiğinde çağrılır (verileri tazelemek için).</summary>
    public virtual void Acildi() { }

    /// <summary>Haritayı oturuma bağlar: yeni ölçüm, parsel seçimi ve toplu işlem işaretleri otomatik yansır.</summary>
    protected void HaritaBagla(ITarlaGorunumu harita)
    {
        harita.ParselSecildi += (_, durum) => Oturum.ParselSec(durum.Parsel.Id);
        Oturum.Yenilendi += () => harita.Guncelle(Oturum.Durumlar);
        Oturum.SecimDegisti += () => harita.SeciliParselId = Oturum.SeciliParselId;
        Oturum.TopluDegisti += () => harita.Isaretle(Oturum.Toplu is { } toplu
            ? toplu.Secilenler.ToDictionary(m => m.ParselId, m => $"{m.Miktar:n0} {Gosterim.Birim(m.Birim)}")
            : null);
    }

    /// <summary>Düzenleme penceresini açar; kaydedilirse tüm sayfalar yenilenir.</summary>
    protected void PencereAc(Func<DuzenlemeFormu> olustur)
    {
        try
        {
            using var pencere = olustur();
            if (pencere.ShowDialog(FindForm()) == DialogResult.OK) Oturum.Yenile();
        }
        catch (Exception hata)
        {
            Hata($"Pencere açılamadı: {hata.Message}");
        }
    }

    protected void Calistir(Action islem, string? basariMesaji = null)
    {
        try
        {
            islem();
            Oturum.Yenile();
            if (basariMesaji != null) Oturum.Bildir(basariMesaji);
        }
        catch (Exception hata)
        {
            Hata($"İşlem yapılamadı: {hata.Message}");
        }
    }

    protected bool Onayla(string mesaj, string baslik = "Onay") =>
        XtraMessageBox.Show(FindForm(), mesaj, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    protected void Hata(string mesaj) =>
        XtraMessageBox.Show(FindForm(), mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

    protected void Bilgi(string mesaj, string baslik) =>
        XtraMessageBox.Show(FindForm(), mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
}
