using AkilliTarim.Core.YapayZeka;
using DevExpress.XtraEditors;
using DevExpress.XtraRichEdit;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>
/// Yapay zekâ danışmanı: tarlanın son ölçümlerini ve saha notlarını Gemini'ye (anahtar yoksa kural tabanlı
/// danışmana) gönderir, yanıtı biçimli metin olarak gösterir. İstek arka planda çalışır, ekran donmaz.
/// </summary>
public class DanismanSayfasi : Sayfa
{
    private readonly RichEditControl _metin = new() { Dock = DockStyle.Fill, ReadOnly = true, ActiveViewType = RichEditViewType.Simple };
    private readonly LabelControl _kaynak = Tasarim.Aciklama();
    private readonly MarqueeProgressBarControl _bekleme = new() { Dock = DockStyle.Top, Visible = false };
    private readonly SimpleButton _analizEt;
    private readonly SimpleButton _kopyala;
    private string? _hata;

    public DanismanSayfasi(TarlaOturumu oturum)
        : base(oturum, "Tarım danışmanı",
            "Danışman son ölçümlere ve saha notlarına bakar; ne yapmanız gerektiğini önceliğe göre yazar. Sonuç PDF raporuna da eklenebilir.")
    {
        _analizEt = Tasarim.Dugme("Tarlayı analiz et", Simgeler.Yildiz, AnalizEt, birincil: true);
        _kopyala = Tasarim.Dugme("Kopyala", null, () => Clipboard.SetText(_metin.Text));
        BaslikDugmeleri.Controls.Add(_analizEt);
        BaslikDugmeleri.Controls.Add(_kopyala);

        _metin.Options.HorizontalRuler.Visibility = RichEditRulerVisibility.Hidden;
        _metin.Options.VerticalRuler.Visibility = RichEditRulerVisibility.Hidden;
        _metin.Views.SimpleView.Padding = new DevExpress.Portable.PortablePadding(Tasarim.P(24), Tasarim.P(16), Tasarim.P(24), Tasarim.P(16));
        _bekleme.Height = Tasarim.P(4);

        Tasarim.Diz(Icerik, _metin, _kaynak, Tasarim.Bosluk(10), _bekleme);
        Oturum.AnalizDegisti += Goster;
        Goster();
    }

    private async void AnalizEt()
    {
        _hata = null;
        try { await Oturum.AnalizEtAsync(); }
        catch (OperationCanceledException) { }
        catch (Exception hata) { _hata = hata.Message; Goster(); }
    }

    private void Goster()
    {
        if (IsDisposed) return;
        _bekleme.Visible = Oturum.AnalizSuruyor;
        _analizEt.Enabled = !Oturum.AnalizSuruyor;
        _analizEt.Text = Oturum.SonAnaliz == null ? "Tarlayı analiz et" : "Yeniden analiz et";
        _kopyala.Enabled = Oturum.SonAnaliz != null && !Oturum.AnalizSuruyor;
        string anahtarNotu = Oturum.GeminiVar ? "" : "   ·   Gemini anahtarı tanımlı değil, kural tabanlı analiz kullanılıyor";

        if (Oturum.AnalizSuruyor)
        {
            _kaynak.Text = "Danışman tarlayı inceliyor, bu birkaç saniye sürebilir..." + anahtarNotu;
            if (Oturum.SonAnaliz == null) _metin.HtmlText = MetinBicimlendirici.Html("Tarla verileri inceleniyor, lütfen bekleyin...");
        }
        else if (_hata != null)
        {
            _kaynak.Text = "Analiz yapılamadı." + anahtarNotu;
            _metin.HtmlText = MetinBicimlendirici.Html($"**Analiz yapılamadı.**\n{_hata}\n\nİnternet bağlantınızı kontrol edip yeniden deneyin.");
        }
        else if (Oturum.SonAnaliz is { } analiz)
        {
            _kaynak.Text = $"Kaynak: <b>{analiz.Kaynak}</b>   ·   {Oturum.SonAnalizZamani:dd.MM.yyyy HH:mm}" + anahtarNotu;
            _metin.HtmlText = MetinBicimlendirici.Html(analiz.Metin);
        }
        else
        {
            _kaynak.Text = "Henüz analiz yapılmadı." + anahtarNotu;
            _metin.HtmlText = MetinBicimlendirici.Html(
                "## Danışman ne yapar?\n" +
                "- Her parselin nem, mineral ve pH değerlerini ideal aralıklarla karşılaştırır.\n" +
                "- Saha notlarınızı (sararma, zararlı, budama) da hesaba katar.\n" +
                "- Önce hangi parsele, ne kadar su veya gübre vermeniz gerektiğini sıralar.\n\n" +
                "Başlamak için sağ üstteki **Tarlayı analiz et** düğmesine basın.");
        }
    }
}
