using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AkilliTarim.UI.Formlar;

/// <summary>Sulama veya mineral takviyesi penceresi: sistem miktar önerir, kullanıcı değiştirip onaylar.</summary>
public class MudahaleFormu : DuzenlemeFormu
{
    private record TurSecenegi(OlcumTuru Tur, string Ad)
    {
        public override string ToString() => Ad;
    }

    private readonly TarlaServisi _servis;
    private readonly ParselDurumu _durum;
    private readonly Dictionary<OlcumTuru, ParametreAraligi> _araliklar;
    private readonly ComboBoxEdit _tur = new();
    private readonly SpinEdit _miktar = new();
    private readonly LabelControl _oneri = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly LabelControl _onizleme = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.Vertical };

    public MudahaleFormu(TarlaServisi servis, ParselDurumu durum, IEnumerable<ParametreAraligi> araliklar, OlcumTuru baslangic)
        : base($"Parsel {durum.Parsel.Numara}: sulama / takviye", "Uygula", 500, 260)
    {
        _servis = servis;
        _durum = durum;
        _araliklar = araliklar.ToDictionary(a => a.Tur);

        _tur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var tur in Enum.GetValues<OlcumTuru>().Where(t => t != OlcumTuru.PH))
            _tur.Properties.Items.Add(new TurSecenegi(tur, tur == OlcumTuru.Nem ? "Sulama (nem)" : $"{Gosterim.Baslik(tur)} takviyesi"));

        _miktar.Properties.MinValue = 0;
        _miktar.Properties.MaxValue = 100_000;
        _miktar.Properties.Increment = 10;
        _miktar.Properties.IsFloatValue = true;
        _miktar.Properties.Mask.EditMask = "n1";

        Satir("İşlem", _tur);
        Satir("Öneri", _oneri);
        Satir("Miktar", _miktar);
        Satir("Sonuç", _onizleme);

        _tur.SelectedIndexChanged += (_, _) => TurDegisti();
        _miktar.EditValueChanged += (_, _) => Onizle();
        _tur.SelectedItem = _tur.Properties.Items.Cast<TurSecenegi>().FirstOrDefault(s => s.Tur == baslangic)
                            ?? _tur.Properties.Items[0];
    }

    private OlcumTuru SeciliTur => ((TurSecenegi)_tur.SelectedItem).Tur;

    private void TurDegisti()
    {
        var ornek = Mudahale.Olustur(SeciliTur, _durum.Parsel.Id);
        var aralik = _araliklar[SeciliTur];
        double deger = _durum.Olcum.DegerAl(SeciliTur);
        var oneri = _servis.Oner(_durum.Parsel.Id, SeciliTur);

        _miktar.Properties.Mask.EditMask = "n1";
        _miktar.Properties.NullText = ornek.Birim;
        _oneri.Text = oneri == null
            ? $"Şu an {deger:0.##} {aralik.Birim}, ideal aralıkta ya da üstünde. <b>Takviye önerilmiyor.</b>"
            : $"Şu an {deger:0.##} {aralik.Birim} (ideal {aralik.Min:0.##}-{aralik.Max:0.##}). " +
              $"Aralığın ortasına getirmek için önerilen: <b>{oneri.Miktar:0.#} {oneri.Birim}</b>";
        _miktar.Value = (decimal)(oneri?.Miktar ?? 0);
        Onizle();
    }

    private Mudahale? MudahaleOlustur()
    {
        double miktar = (double)_miktar.Value;
        if (miktar <= 0) return null;
        var mudahale = Mudahale.Olustur(SeciliTur, _durum.Parsel.Id);
        mudahale.Miktar = miktar;
        return mudahale;
    }

    private void Onizle()
    {
        var ornek = Mudahale.Olustur(SeciliTur, _durum.Parsel.Id);
        var aralik = _araliklar[SeciliTur];
        var mudahale = MudahaleOlustur();
        if (mudahale == null)
        {
            _onizleme.Text = $"Miktarı {ornek.Birim} cinsinden girin.";
            return;
        }

        double once = _durum.Olcum.DegerAl(SeciliTur);
        double sonra = _servis.Onizle(mudahale).DegerAl(SeciliTur);
        var renk = aralik.SapmaOrani(sonra) == 0 ? Gosterim.Iyi : Gosterim.Kotu;
        _onizleme.Text = $"{mudahale.Miktar:0.#} {mudahale.Birim} ile {TarlaAnalizcisi.Ad(SeciliTur)}: " +
                         $"{once:0.##} → <b><color={Gosterim.Hex(renk)}>{sonra:0.##} {aralik.Birim}</color></b>";
    }

    protected override bool KaydetmeyiDene()
    {
        var mudahale = MudahaleOlustur() ?? throw new ArgumentException("Miktar sıfırdan büyük olmalı.");
        var aralik = _araliklar[SeciliTur];
        double sonra = _servis.Onizle(mudahale).DegerAl(SeciliTur);
        if (sonra > aralik.Max && XtraMessageBox.Show(this,
                $"Bu miktarla değer {sonra:0.##} {aralik.Birim} olacak ve ideal üst sınırı ({aralik.Max:0.##}) aşacak.\nYine de uygulansın mı?",
                "Fazla miktar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return false;

        _servis.Uygula(mudahale);
        return true;
    }
}
