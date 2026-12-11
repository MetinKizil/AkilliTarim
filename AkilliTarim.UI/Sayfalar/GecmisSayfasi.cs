namespace AkilliTarim.UI.Sayfalar;

/// <summary>Tüm sulama ve takviye kayıtları, en yeniden eskiye. Yanlış girilen kayıt silinebilir.</summary>
public class GecmisSayfasi : ListeSayfasi<GecmisSatiri>
{
    public GecmisSayfasi(TarlaOturumu oturum)
        : base(oturum, "İşlem geçmişi", "Yapılan tüm sulama ve takviyeler. Bir kaydı silmek yalnızca geçmişten kaldırır, tarladaki etkisini geri almaz.",
            "Henüz sulama veya takviye yapılmadı.")
    {
        Kur(Tasarim.Dugme("Seçili kaydı sil", Simgeler.Sil, Sil));
    }

    protected override IEnumerable<GecmisSatiri> Satirlar(int? parselId) =>
        Oturum.Durumlar
            .Where(d => parselId == null || d.Parsel.Id == parselId)
            .SelectMany(d => Oturum.Servis.Mudahaleler(d.Parsel.Id)
                .Select(m => new GecmisSatiri(m.Zaman, d.Parsel.Numara, Gosterim.IslemAdi(m.HedefTur), $"{m.Miktar:n1} {m.Birim}", m.Id)))
            .OrderByDescending(s => s.Tarih);

    private void Sil()
    {
        if (Secili is not { } satir) return;
        if (Onayla($"Parsel {satir.Parsel}, {satir.Tarih:dd.MM.yyyy HH:mm} tarihli \"{satir.Islem}\" kaydı geçmişten silinecek.\n" +
                   "İşlemin tarladaki etkisi geri alınmaz. Emin misiniz?", "Silme onayı"))
            Calistir(() => Oturum.Servis.MudahaleSil(satir.Id), "Kayıt geçmişten silindi.");
    }
}
