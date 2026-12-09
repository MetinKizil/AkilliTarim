using AkilliTarim.Core.Servisler;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;

namespace AkilliTarim.UI;

// DevExpress kurulumunu doğrulamak için geçici ekran; 3. aşamada tarla haritasıyla değiştirilecek.
public partial class Form1 : XtraForm
{
    public Form1(TarlaServisi servis)
    {
        InitializeComponent();
        var durumlar = servis.Durumlar();
        Text = $"Akıllı Zeytin Tarlası - {durumlar.Count} parsel";
        Width = 900;
        Height = 600;

        var tablo = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(tablo);
        tablo.DataSource = durumlar.Select(d => new
        {
            Parsel = d.Parsel.Numara,
            Puan = d.VerimPuani,
            d.Olcum.Nem,
            d.Olcum.Azot,
            d.Olcum.Fosfor,
            d.Olcum.Potasyum,
            d.Olcum.Demir,
            d.Olcum.Cinko,
            d.Olcum.PH,
            Uyari = d.Uyarilar.Count
        }).ToList();
    }
}
