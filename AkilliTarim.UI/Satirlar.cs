using System.ComponentModel;
using AkilliTarim.Core.Modeller;

namespace AkilliTarim.UI;

/// <summary>Parsel detay tablosundaki bir satır. Konum: değerin ideal aralıktaki yeri (0 = alt sınır, 1 = üst sınır).</summary>
public record DetaySatiri(
    [property: DisplayName("Ölçüm")] string Olcum,
    [property: DisplayName("Değer")] string Deger,
    [property: DisplayName("İdeal aralık")] string IdealAralik,
    [property: DisplayName("Aralıktaki yeri")] double Konum,
    [property: DisplayName("Durum")] string Durum,
    [property: Browsable(false)] UyariSeviyesi? Seviye,
    [property: Browsable(false)] OlcumTuru Tur);

/// <summary>Sulama/takviye geçmişindeki bir satır.</summary>
public record GecmisSatiri(
    [property: DisplayName("Tarih")] DateTime Tarih,
    [property: DisplayName("Parsel")] int Parsel,
    [property: DisplayName("İşlem")] string Islem,
    [property: DisplayName("Miktar")] string Miktar,
    [property: Browsable(false)] int Id);

/// <summary>Saha gözlemleri listesindeki bir satır.</summary>
public record GozlemSatiri(
    [property: DisplayName("Tarih")] DateTime Tarih,
    [property: DisplayName("Parsel")] int Parsel,
    [property: DisplayName("Gözlem")] string Aciklama,
    [property: Browsable(false)] Gozlem Kaynak);

/// <summary>Sulama ve takviye sayfasındaki öneri satırı.</summary>
public record OneriSatiri(
    [property: DisplayName("İşlem")] string Islem,
    [property: DisplayName("Parsel")] int Parsel,
    [property: DisplayName("Şu an")] string SuAn,
    [property: DisplayName("İdeal aralık")] string Ideal,
    [property: DisplayName("Önerilen miktar")] string Miktar,
    [property: Browsable(false)] OlcumTuru Tur,
    [property: Browsable(false)] int ParselId);

/// <summary>Raporlar sayfasında kaydedilmiş bir rapor dosyası.</summary>
public record RaporSatiri(
    [property: DisplayName("Rapor")] string Ad,
    [property: DisplayName("Tür")] string Tur,
    [property: DisplayName("Oluşturulma")] DateTime Tarih,
    [property: DisplayName("Boyut")] string Boyut,
    [property: Browsable(false)] string Yol);

/// <summary>Ayarlar sayfasındaki ideal aralık satırı.</summary>
public record AralikSatiri(
    [property: DisplayName("Ölçüm")] string Olcum,
    [property: DisplayName("Alt sınır")] double Min,
    [property: DisplayName("Üst sınır")] double Max,
    [property: DisplayName("Birim")] string Birim);
