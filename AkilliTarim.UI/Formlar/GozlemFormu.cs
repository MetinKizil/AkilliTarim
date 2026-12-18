using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Formlar;

/// <summary>Saha gözlemi ekleme ve düzenleme penceresi.</summary>
public class GozlemFormu : DuzenlemeFormu
{
    private readonly TarlaServisi _servis;
    private readonly Gozlem _gozlem;
    private readonly DateEdit _tarih = new();
    private readonly MemoEdit _aciklama = new();

    public GozlemFormu(TarlaServisi servis, Gozlem gozlem, int parselNumara)
        : base(gozlem.Id == 0 ? $"Parsel {parselNumara}: yeni gözlem" : $"Parsel {parselNumara}: gözlemi düzenle", "Kaydet", 480, 290)
    {
        _servis = servis;
        _gozlem = gozlem;

        _tarih.Properties.CalendarTimeEditing = DevExpress.Utils.DefaultBoolean.True;
        _tarih.Properties.DisplayFormat.FormatString = _tarih.Properties.EditFormat.FormatString = "dd.MM.yyyy HH:mm";
        _tarih.Properties.Mask.EditMask = "dd.MM.yyyy HH:mm";
        _tarih.DateTime = gozlem.Tarih;
        _aciklama.Properties.MaxLength = Gozlem.EnUzun;
        _aciklama.Text = gozlem.Aciklama;

        Satir("Tarih", _tarih);
        Satir("Açıklama", _aciklama, 120);
        // Dikey otomatik boyut: uzun ipucu kesilmek yerine alt satıra geçer.
        Satir("", new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = $"Örnek: yapraklarda sararma, budama yapıldı, zararlı görüldü. En fazla {Gozlem.EnUzun} karakter."
        });
    }

    protected override bool KaydetmeyiDene()
    {
        if (_tarih.DateTime > DateTime.Now.AddMinutes(5))
            throw new ArgumentException("Gözlem tarihi gelecekte olamaz.");
        _gozlem.Aciklama = _aciklama.Text; // boş veya çok uzunsa model hata verir
        _gozlem.Tarih = _tarih.DateTime;
        _servis.GozlemKaydet(_gozlem);
        return true;
    }
}
