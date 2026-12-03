using AkilliTarim.Core.Servisler;

namespace AkilliTarim.UI;

// Geçici ana form; DevExpress kurulunca tarla haritası ekranıyla değiştirilecek.
public partial class Form1 : Form
{
    public Form1(TarlaServisi servis)
    {
        InitializeComponent();
        Text = $"Akıllı Zeytin Tarlası - {servis.Durumlar().Count} parsel";
    }
}
