using System.ComponentModel;
using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliTarim.UI.Formlar;

/// <summary>Zeytin için ideal değer aralıklarını düzenleme penceresi.</summary>
public class AraliklarFormu : DuzenlemeFormu
{
    private class AralikSatiri(ParametreAraligi kaynak)
    {
        [Browsable(false)] public ParametreAraligi Kaynak { get; } = kaynak;
        [DisplayName("Ölçüm")] public string Olcum { get; } = Gosterim.Baslik(kaynak.Tur);
        [DisplayName("Alt sınır")] public double Min { get; set; } = kaynak.Min;
        [DisplayName("Üst sınır")] public double Max { get; set; } = kaynak.Max;
        [DisplayName("Birim")] public string Birim { get; } = kaynak.Birim;
    }

    private readonly TarlaServisi _servis;
    private readonly List<AralikSatiri> _satirlar;
    private readonly GridView _gorunum;

    public AraliklarFormu(TarlaServisi servis)
        : base("İdeal değer aralıkları", "Kaydet", 560, 400)
    {
        _servis = servis;
        _satirlar = servis.Araliklar().Select(a => new AralikSatiri(a)).ToList();

        var tablo = new GridControl { Dock = DockStyle.Fill };
        _gorunum = new GridView(tablo);
        tablo.MainView = _gorunum;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsCustomization.AllowSort = false;
        _gorunum.ShowingEditor += (_, e) =>
            e.Cancel = _gorunum.FocusedColumn.FieldName is not (nameof(AralikSatiri.Min) or nameof(AralikSatiri.Max));
        tablo.DataSource = _satirlar;

        var aciklama = new DevExpress.XtraEditors.LabelControl
        {
            Text = "Alt ve üst sınır hücrelerine tıklayıp değiştirin. Uyarılar ve verim puanı bu aralıklara göre hesaplanır.",
            Dock = DockStyle.Top,
            AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical,
            Padding = new Padding(0, 0, 0, 10)
        };
        Icerik.Controls.Clear();
        Icerik.Controls.Add(tablo);
        Icerik.Controls.Add(aciklama);
    }

    protected override bool KaydetmeyiDene()
    {
        _gorunum.CloseEditor();
        _gorunum.UpdateCurrentRow();

        // Önce hepsini doğrula, sonra kaydet: yarım kayıt olmasın.
        foreach (var satir in _satirlar)
        {
            try { satir.Kaynak.SinirlariAyarla(satir.Min, satir.Max); }
            catch (ArgumentException hata) { throw new ArgumentException($"{satir.Olcum}: {hata.Message}"); }
        }
        foreach (var satir in _satirlar) _servis.AralikGuncelle(satir.Kaynak);
        return true;
    }
}
