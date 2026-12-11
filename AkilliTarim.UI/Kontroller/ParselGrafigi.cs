using AkilliTarim.Core.Modeller;
using AkilliTarim.Core.Servisler;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AkilliTarim.UI.Kontroller;

/// <summary>Seçili parselin bir ölçümünün zaman içindeki değişimi; ideal aralık yeşil bant olarak gösterilir.</summary>
public class ParselGrafigi : XtraUserControl
{
    private const int NoktaSayisi = 120;

    private record OlcumSecenegi(OlcumTuru Tur)
    {
        public override string ToString() => Gosterim.Baslik(Tur);
    }

    private record Nokta(DateTime Zaman, double Deger);

    private readonly ComboBoxEdit _olcum = new() { Dock = DockStyle.Left, Width = 180 };
    private readonly LabelControl _aciklama = new() { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 0, 0) };
    private readonly ChartControl _grafik = new() { Dock = DockStyle.Fill };
    private readonly Series _seri = new("Değer", ViewType.Line);
    private TarlaServisi? _servis;
    private int? _parselId;
    private Dictionary<OlcumTuru, ParametreAraligi> _araliklar = [];

    public ParselGrafigi()
    {
        _olcum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var tur in Enum.GetValues<OlcumTuru>()) _olcum.Properties.Items.Add(new OlcumSecenegi(tur));
        _olcum.SelectedIndex = 0;
        _olcum.SelectedIndexChanged += (_, _) => Ciz();

        _aciklama.Appearance.ForeColor = Color.DimGray;
        _aciklama.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _aciklama.AutoSizeMode = LabelAutoSizeMode.None;
        _aciklama.Text = $"Son {NoktaSayisi} ölçüm. Yeşil bant ideal aralıktır.";

        _seri.ArgumentScaleType = ScaleType.DateTime;
        _seri.ArgumentDataMember = nameof(Nokta.Zaman);
        _seri.ValueDataMembers.AddRange(nameof(Nokta.Deger));
        var gorunum = (LineSeriesView)_seri.View;
        gorunum.Color = Gosterim.Su;
        gorunum.LineStyle.Thickness = 2;
        gorunum.MarkerVisibility = DefaultBoolean.False;
        _grafik.Series.Add(_seri);
        _grafik.Legend.Visibility = DefaultBoolean.False;
        _grafik.BorderOptions.Visibility = DefaultBoolean.False;
        _grafik.CrosshairOptions.ShowArgumentLine = true;

        var diyagram = (XYDiagram)_grafik.Diagram;
        diyagram.AxisX.DateTimeScaleOptions.MeasureUnit = DateTimeMeasureUnit.Second;
        diyagram.AxisX.Label.TextPattern = "{A:HH:mm}";
        diyagram.AxisY.WholeRange.AlwaysShowZeroLevel = false;
        diyagram.AxisY.GridLines.Color = Color.FromArgb(230, 230, 230);
        _seri.CrosshairLabelPattern = "{A:dd.MM HH:mm}: {V:0.##}";

        var ust = new PanelControl { Dock = DockStyle.Top, Height = 38, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(6) };
        ust.Controls.Add(_aciklama);
        ust.Controls.Add(_olcum);
        Controls.Add(_grafik);
        Controls.Add(ust);
    }

    /// <summary>Gösterilecek parseli ayarlar ve grafiği yeniden çizer.</summary>
    public void Goster(TarlaServisi servis, int? parselId, IEnumerable<ParametreAraligi> araliklar, OlcumTuru? tur = null)
    {
        _servis = servis;
        _parselId = parselId;
        _araliklar = araliklar.ToDictionary(a => a.Tur);
        if (tur is { } secilen)
            _olcum.SelectedItem = _olcum.Properties.Items.Cast<OlcumSecenegi>().First(s => s.Tur == secilen);
        Ciz();
    }

    private void Ciz()
    {
        if (_servis == null || _parselId is not { } id || _olcum.SelectedItem is not OlcumSecenegi secenek) return;
        var tur = secenek.Tur;
        var noktalar = _servis.OlcumGecmisi(id, NoktaSayisi).Select(o => new Nokta(o.Zaman, o.DegerAl(tur))).ToList();
        _seri.DataSource = noktalar;

        var diyagram = (XYDiagram)_grafik.Diagram;
        diyagram.AxisY.Strips.Clear();
        if (!_araliklar.TryGetValue(tur, out var aralik) || noktalar.Count == 0) return;

        var bant = new Strip("İdeal", aralik.Min, aralik.Max) { Color = Color.FromArgb(60, Gosterim.Iyi) };
        bant.FillStyle.FillMode = DevExpress.XtraCharts.FillMode.Solid;
        bant.LegendText = "İdeal aralık";
        diyagram.AxisY.Strips.Add(bant);

        // Eksen, hem verileri hem de ideal bandı içine alacak şekilde ayarlanır.
        double enAz = Math.Min(noktalar.Min(n => n.Deger), aralik.Min);
        double enCok = Math.Max(noktalar.Max(n => n.Deger), aralik.Max);
        double pay = Math.Max((enCok - enAz) * 0.1, 0.1);
        diyagram.AxisY.WholeRange.SetMinMaxValues(enAz - pay, enCok + pay);
        diyagram.AxisY.VisualRange.SetMinMaxValues(enAz - pay, enCok + pay);
        diyagram.AxisY.Title.Text = aralik.Birim;
        diyagram.AxisY.Title.Visibility = DefaultBoolean.True;
    }
}
