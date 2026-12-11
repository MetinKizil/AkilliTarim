using AkilliTarim.Core.Modeller;
using AkilliTarim.UI.Formlar;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>Sahada gözle görülenler (sararma, zararlı, budama...). Danışman bu notları da dikkate alır.</summary>
public class NotlarSayfasi : ListeSayfasi<GozlemSatiri>
{
    public NotlarSayfasi(TarlaOturumu oturum)
        : base(oturum, "Saha notları", "Sahada gördüklerinizi yazın: yaprak sararması, zararlı, budama. Tarım danışmanı analizde bu notları da okur.",
            "Henüz saha notu yok. \"Yeni not\" ile ilk notu ekleyin.")
    {
        Kur(Tasarim.Dugme("Yeni not", Simgeler.Ekle, Ekle, birincil: true),
            Tasarim.Dugme("Düzenle", Simgeler.Kalem, Duzenle),
            Tasarim.Dugme("Sil", Simgeler.Sil, Sil));
        Gorunum.DoubleClick += (_, _) => Duzenle();
    }

    protected override IEnumerable<GozlemSatiri> Satirlar(int? parselId)
    {
        var numaralar = Oturum.Durumlar.ToDictionary(d => d.Parsel.Id, d => d.Parsel.Numara);
        return Oturum.Servis.Gozlemler(parselId)
            .Select(g => new GozlemSatiri(g.Tarih, numaralar.GetValueOrDefault(g.ParselId), g.Aciklama, g))
            .OrderByDescending(s => s.Tarih);
    }

    private void Ekle()
    {
        // Not, süzgeçteki parsele; süzgeç "Tüm parseller" ise haritada seçili parsele eklenir.
        var durum = Oturum.Durumlar.FirstOrDefault(d => d.Parsel.Id == (SuzulenParselId ?? Oturum.SeciliParselId));
        if (durum == null)
        {
            Bilgi("Notun hangi parsele ait olduğunu seçin: üstteki \"Göster\" listesinden bir parsel seçin.", "Yeni not");
            return;
        }
        PencereAc(() => new GozlemFormu(Oturum.Servis, new Gozlem { ParselId = durum.Parsel.Id }, durum.Parsel.Numara));
    }

    private void Duzenle()
    {
        if (Secili is { } satir) PencereAc(() => new GozlemFormu(Oturum.Servis, satir.Kaynak, satir.Parsel));
    }

    private void Sil()
    {
        if (Secili is not { } satir) return;
        if (Onayla($"Parsel {satir.Parsel}: \"{satir.Aciklama}\" notu silinecek. Emin misiniz?", "Silme onayı"))
            Calistir(() => Oturum.Servis.GozlemSil(satir.Kaynak.Id), "Not silindi.");
    }
}
