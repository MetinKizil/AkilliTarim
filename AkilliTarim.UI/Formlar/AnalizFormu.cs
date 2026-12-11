using System.Net.Http;
using AkilliTarim.Core.Servisler;
using AkilliTarim.Core.YapayZeka;
using DevExpress.XtraEditors;
using DevExpress.XtraRichEdit;

namespace AkilliTarim.UI.Formlar;

/// <summary>
/// Yapay zekâ analiz penceresi. Tarlanın durumunu danışmana gönderir, yanıtı biçimli metin olarak gösterir.
/// İstek arka planda (async) yapılır; pencere bu sırada donmaz ve kapatılırsa istek iptal edilir.
/// </summary>
public class AnalizFormu : XtraForm
{
    // Uygulama boyunca tek HttpClient kullanılır (her istekte yenisini açmak bağlantıları tüketir).
    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(60) };

    private readonly TarlaServisi _servis;
    private readonly RichEditControl _metin = new() { Dock = DockStyle.Fill, ReadOnly = true, ActiveViewType = RichEditViewType.Simple };
    private readonly LabelControl _kaynak = new() { AllowHtmlString = true, Dock = DockStyle.Fill };
    private readonly MarqueeProgressBarControl _bekleme = new() { Dock = DockStyle.Top, Height = 6, Visible = false };
    private readonly SimpleButton _yenile = new() { Text = "Yeniden analiz et", Dock = DockStyle.Right };
    private readonly SimpleButton _kopyala = new() { Text = "Kopyala", Dock = DockStyle.Right };
    private CancellationTokenSource? _iptal;

    /// <summary>Son başarılı analiz (rapora eklemek için). Analiz yapılamadıysa null.</summary>
    public AnalizSonucu? Sonuc { get; private set; }

    public AnalizFormu(TarlaServisi servis)
    {
        _servis = servis;
        Text = "Yapay zekâ ile tarla analizi";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        Size = new Size(LogicalToDeviceUnits(760), LogicalToDeviceUnits(640));

        _metin.Options.HorizontalRuler.Visibility = RichEditRulerVisibility.Hidden;
        _metin.Options.VerticalRuler.Visibility = RichEditRulerVisibility.Hidden;
        _metin.Views.SimpleView.Padding = new DevExpress.Portable.PortablePadding(18, 12, 18, 12);

        var alt = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = LogicalToDeviceUnits(54),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(LogicalToDeviceUnits(14), LogicalToDeviceUnits(10), LogicalToDeviceUnits(14), LogicalToDeviceUnits(12))
        };
        var kapat = new SimpleButton { Text = "Kapat", Dock = DockStyle.Right, DialogResult = DialogResult.Cancel };
        foreach (var dugme in new[] { _yenile, _kopyala, kapat }) dugme.Width = LogicalToDeviceUnits(dugme == _yenile ? 150 : 100);
        alt.Controls.Add(_kaynak);
        alt.Controls.Add(_yenile);
        alt.Controls.Add(Bosluk());
        alt.Controls.Add(_kopyala);
        alt.Controls.Add(Bosluk());
        alt.Controls.Add(kapat);
        _kaynak.Appearance.ForeColor = Color.DimGray;
        _kaynak.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _kaynak.AutoSizeMode = LabelAutoSizeMode.None;

        Controls.Add(_metin);
        Controls.Add(_bekleme);
        Controls.Add(alt);
        CancelButton = kapat;

        _yenile.Click += async (_, _) => await AnalizEtAsync();
        _kopyala.Click += (_, _) => Clipboard.SetText(_metin.Text);
        Shown += async (_, _) => await AnalizEtAsync();
        FormClosing += (_, _) => _iptal?.Cancel();
    }

    private PanelControl Bosluk() =>
        new() { Dock = DockStyle.Right, Width = LogicalToDeviceUnits(8), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

    private async Task AnalizEtAsync()
    {
        _iptal?.Cancel();
        _iptal = new CancellationTokenSource();
        var iptal = _iptal.Token;

        _yenile.Enabled = _kopyala.Enabled = false;
        _bekleme.Visible = true;
        _metin.HtmlText = MetinBicimlendirici.Html("Tarla verileri inceleniyor, lütfen bekleyin...");
        var danisman = DanismanFabrikasi.Olustur(Istemci, _servis.Araliklar());
        _kaynak.Text = danisman is KuralDanismani
            ? "Kaynak: kural tabanlı analiz  <color=gray>(GEMINI_API_KEY tanımlı değil)</color>"
            : "Kaynak: Gemini'ye soruluyor...";

        try
        {
            var sonuc = await _servis.AnalizEtAsync(danisman, iptal);
            if (iptal.IsCancellationRequested || IsDisposed) return;
            Sonuc = sonuc;
            _metin.HtmlText = MetinBicimlendirici.Html(sonuc.Metin);
            _kaynak.Text = $"Kaynak: <b>{sonuc.Kaynak}</b>   ·   {DateTime.Now:HH:mm}" +
                           (danisman is KuralDanismani ? "   <color=gray>(GEMINI_API_KEY tanımlı değil)</color>" : "");
        }
        catch (OperationCanceledException)
        {
            // Pencere kapatıldı veya yeniden analiz istendi.
        }
        catch (Exception hata)
        {
            if (IsDisposed) return;
            _metin.HtmlText = MetinBicimlendirici.Html($"**Analiz yapılamadı.**\n{hata.Message}");
            _kaynak.Text = "Kaynak: -";
        }
        finally
        {
            if (!IsDisposed)
            {
                _bekleme.Visible = false;
                _yenile.Enabled = _kopyala.Enabled = true;
            }
        }
    }
}
