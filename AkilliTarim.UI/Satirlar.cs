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

/// <summary>Bildirim listesindeki bir satır.</summary>
public record BildirimSatiri(
    [property: DisplayName("Seviye")] string Seviye,
    [property: DisplayName("Parsel")] int Parsel,
    [property: DisplayName("Bildirim")] string Mesaj,
    [property: Browsable(false)] int ParselId,
    [property: Browsable(false)] UyariSeviyesi SeviyeTuru,
    [property: Browsable(false)] OlcumTuru Tur);

/// <summary>Sulama/takviye geçmişindeki bir satır.</summary>
public record GecmisSatiri(
    [property: DisplayName("Tarih")] DateTime Tarih,
    [property: DisplayName("İşlem")] string Islem,
    [property: DisplayName("Miktar")] string Miktar,
    [property: Browsable(false)] int Id);

/// <summary>Saha gözlemleri listesindeki bir satır.</summary>
public record GozlemSatiri(
    [property: DisplayName("Tarih")] DateTime Tarih,
    [property: DisplayName("Gözlem")] string Aciklama,
    [property: Browsable(false)] Gozlem Kaynak);
