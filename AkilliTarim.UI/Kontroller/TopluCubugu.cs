using AkilliTarim.Core.Modeller;
using AkilliTarim.UI.Sayfalar;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AkilliTarim.UI.Kontroller;

/// <summary>
/// Toplu sulama/takviye açıkken haritanın üstünde görünen çubuk: kaç parselin işaretli olduğunu,
/// toplam miktarı ve uygulama düğmesini gösterir. Oturumu dinler; hangi sayfada olursa olsun aynı durumu gösterir.
/// </summary>
public class TopluCubugu : XtraUserControl
{
    private readonly TarlaOturumu _oturum;
    private readonly ComboBoxEdit _tur = new();
    private readonly LabelControl _yazi = Tasarim.Etiket(html: true);
    private readonly SimpleButton _uygula;
    private bool _dolduruluyor;

    private record Secenek(OlcumTuru Tur, string Ad)
    {
        public override string ToString() => Ad;
    }

    public TopluCubugu(TarlaOturumu oturum)
    {
        _oturum = oturum;
        Dock = DockStyle.Top;
        Visible = false;
        Padding = Tasarim.P(12, 10, 12, 10);
        Appearance.BackColor = Color.FromArgb(228, 239, 250);
        Appearance.Options.UseBackColor = true;

        _tur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _tur.Width = Tasarim.P(240);
        _tur.Dock = DockStyle.Left;
        _tur.SelectedIndexChanged += (_, _) =>
        {
            if (!_dolduruluyor && _tur.SelectedItem is Secenek s && s.Tur != _oturum.Toplu?.Tur) _oturum.TopluBaslat(s.Tur);
        };

        _yazi.Dock = DockStyle.Fill;
        _yazi.AutoSizeMode = LabelAutoSizeMode.None;
        _yazi.Padding = Tasarim.P(12, 0, 8, 0);
        _yazi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _uygula = Tasarim.Dugme("Uygula", Simgeler.Damla, Uygula, birincil: true);
        var dugmeler = Tasarim.DugmeSiras(true, _uygula, Tasarim.Dugme("Vazgeç", null, _oturum.TopluBitir));
        dugmeler.Dock = DockStyle.Right;

        Controls.Add(_yazi);
        Controls.Add(_tur);
        Controls.Add(dugmeler);
        Height = Tasarim.P(54);

        _oturum.TopluDegisti += Goster;
    }

    private void Goster()
    {
        Visible = _oturum.Toplu != null;
        if (_oturum.Toplu is not { } toplu) return;

        _dolduruluyor = true;
        _tur.Properties.Items.BeginUpdate();
        _tur.Properties.Items.Clear();
        foreach (var tur in Enum.GetValues<OlcumTuru>().Where(t => t != OlcumTuru.PH))
            _tur.Properties.Items.Add(new Secenek(tur, $"{Gosterim.IslemAdi(tur)}  ({_oturum.Servis.TopluOneriler(tur).Count} parsel)"));
        _tur.Properties.Items.EndUpdate();
        _tur.SelectedItem = _tur.Properties.Items.Cast<Secenek>().First(s => s.Tur == toplu.Tur);
        _dolduruluyor = false;

        bool sulama = toplu.Tur == OlcumTuru.Nem;
        _uygula.Text = sulama ? "Sula" : "Takviye uygula";
        _uygula.ImageOptions.SvgImage = sulama ? Simgeler.Damla : Simgeler.Filiz;

        var secilenler = toplu.Secilenler;
        if (toplu.Oneriler.Count == 0)
        {
            _yazi.Text = $"<b>{Gosterim.IslemAdi(toplu.Tur)}</b> gereken parsel yok. Tüm parseller ideal alt sınırın üzerinde.";
            _uygula.Enabled = false;
            return;
        }
        string birim = toplu.Oneriler.Values.First().Birim;
        _yazi.Text = $"<b>{secilenler.Count} / {toplu.Oneriler.Count} parsel</b> işaretli, toplam <b>{secilenler.Sum(m => m.Miktar):n0} {birim}</b>.  " +
                     "Parsele tıklayarak işareti kaldırın veya ekleyin.";
        _uygula.Enabled = secilenler.Count > 0;
    }

    private void Uygula()
    {
        if (_oturum.Toplu is not { } toplu || toplu.Secili.Count == 0) return;
        var secilenler = toplu.Secilenler;
        string soru = $"{secilenler.Count} parsele toplam {secilenler.Sum(m => m.Miktar):n0} {secilenler[0].Birim} uygulanacak " +
                      $"({Gosterim.IslemAdi(toplu.Tur).ToLower()}). Onaylıyor musunuz?";
        if (XtraMessageBox.Show(FindForm(), soru, "Toplu işlem", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            _oturum.TopluUygula();
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show(FindForm(), $"Toplu işlem yapılamadı: {hata.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
