using AkilliTarim.Core.Modeller;

namespace AkilliTarim.UI.Kontroller;

/// <summary>Tarlayı gösteren her görünümün (2B harita, 3B sahne) ortak sözleşmesi.</summary>
public interface ITarlaGorunumu
{
    int? SeciliParselId { get; set; }
    event EventHandler<ParselDurumu>? ParselSecildi;
    void Guncelle(List<ParselDurumu> durumlar);

    /// <summary>Toplu işlemde seçilen parselleri işaretler (parsel kimliği → kısa etiket, ör. "1.602 L"). null: işaretleri kaldırır.</summary>
    void Isaretle(IReadOnlyDictionary<int, string>? isaretler);
}
