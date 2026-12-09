using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Formlar;

/// <summary>Parsel bilgilerini (ağaç sayısı, not) düzenleme penceresi.</summary>
public class ParselFormu : DuzenlemeFormu
{
    private const int NotUzunlugu = 200;
    private readonly TarlaServisi _servis;
    private readonly Parsel _parsel;
    private readonly SpinEdit _agac = new();
    private readonly MemoEdit _not = new();

    public ParselFormu(TarlaServisi servis, Parsel parsel)
        : base($"Parsel {parsel.Numara}: bilgileri düzenle", "Kaydet", 440, 250)
    {
        _servis = servis;
        _parsel = parsel;

        _agac.Properties.IsFloatValue = false;
        _agac.Properties.MinValue = 0;
        _agac.Properties.MaxValue = 200;
        _agac.Value = parsel.AgacSayisi;
        _not.Properties.MaxLength = NotUzunlugu;
        _not.Text = parsel.Not;

        Satir("Zeytin ağacı", _agac);
        Satir("Not", _not, 90);
    }

    protected override bool KaydetmeyiDene()
    {
        _parsel.AgacSayisi = (int)_agac.Value;
        _parsel.Not = _not.Text.Trim();
        _servis.ParselGuncelle(_parsel);
        return true;
    }
}
