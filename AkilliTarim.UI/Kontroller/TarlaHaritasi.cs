using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using AkilliTarim.Core.Modeller;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Kontroller;

/// <summary>Tarlanın kuşbakışı 2B haritası; parsel rengi verim puanını gösterir.</summary>
public class TarlaHaritasi : XtraUserControl, ITarlaGorunumu
{
    private const float Kenarlik = 14;
    private const float Bosluk = 4;
    private const float KucukHucre = 72;

    private readonly ToolTipController _ipucu = new() { InitialDelay = 150, AutoPopDelay = 8000 };
    private List<ParselDurumu> _durumlar = [];
    private int? _seciliParselId;
    private int? _uzerindekiParselId;
    private IReadOnlyDictionary<int, string>? _isaretler;

    [DefaultValue(6)]
    public int Boyut { get; set; } = 6;

    public event EventHandler<ParselDurumu>? ParselSecildi;

    public TarlaHaritasi()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? SeciliParselId
    {
        get => _seciliParselId;
        set { _seciliParselId = value; Invalidate(); }
    }

    public void Guncelle(List<ParselDurumu> durumlar)
    {
        _durumlar = durumlar;
        Invalidate();
    }

    public void Isaretle(IReadOnlyDictionary<int, string>? isaretler)
    {
        _isaretler = isaretler;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var alan = TarlaAlani();
        if (alan.Width < 60) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using (var yol = OzetKarti.YuvarlakYol(RectangleF.Inflate(alan, 6, 6), 14))
        using (var toprak = new SolidBrush(Gosterim.Toprak))
            g.FillPath(toprak, yol);

        float hucre = alan.Width / Boyut;
        // Piksel cinsinden yazı boyutu: ekran ölçeklemesinden bağımsız olarak hücreye sığar.
        using var numaraYazisi = new Font("Segoe UI", Math.Max(9, hucre * 0.13f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var puanYazisi = new Font("Segoe UI Semibold", Math.Max(11, hucre * 0.30f), FontStyle.Regular, GraphicsUnit.Pixel);
        using var eksikYazisi = new Font("Segoe UI", Math.Max(9, hucre * 0.12f), FontStyle.Regular, GraphicsUnit.Pixel);

        foreach (var durum in _durumlar)
            HucreCiz(g, durum, hucre, numaraYazisi, puanYazisi, eksikYazisi);
    }

    private void HucreCiz(Graphics g, ParselDurumu durum, float hucre, Font numaraYazisi, Font puanYazisi, Font eksikYazisi)
    {
        var kutu = Hucre(durum.Parsel);
        var renk = Gosterim.PuanRengi(durum.VerimPuani);
        bool uzerinde = durum.Parsel.Id == _uzerindekiParselId;
        bool secili = durum.Parsel.Id == _seciliParselId;
        float yaricap = hucre * 0.1f;

        using (var yol = OzetKarti.YuvarlakYol(kutu, yaricap))
        using (var dolgu = new LinearGradientBrush(kutu, ControlPaint.Light(renk, uzerinde ? 0.45f : 0.12f),
                   ControlPaint.Dark(renk, 0.05f), LinearGradientMode.Vertical))
        {
            g.FillPath(dolgu, yol);
            if (_isaretler != null && !_isaretler.ContainsKey(durum.Parsel.Id))
            {
                // Toplu işlemde seçilmeyen parseller soluk görünür.
                using var sis = new SolidBrush(Color.FromArgb(150, Color.White));
                g.FillPath(sis, yol);
            }
            if (secili)
            {
                using var kalem = new Pen(Color.White, Math.Max(3, hucre * 0.05f));
                g.DrawPath(kalem, yol);
            }
        }

        var yaziRengi = Gosterim.YaziRengi(renk);
        using var yazi = new SolidBrush(yaziRengi);
        using var soluk = new SolidBrush(Color.FromArgb(200, yaziRengi));
        var orta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(durum.VerimPuani.ToString(), puanYazisi, yazi, kutu, orta);

        string? etiket = null;
        bool isaretli = _isaretler != null && _isaretler.TryGetValue(durum.Parsel.Id, out etiket);
        if (isaretli) IsaretCiz(g, kutu, hucre, yaricap, etiket!, eksikYazisi);

        // Hücre küçükse yalnızca puan yazılır; ayrıntı ipucunda görünür.
        if (hucre < KucukHucre) return;
        g.DrawString($"#{durum.Parsel.Numara}", numaraYazisi, soluk, kutu.X + hucre * 0.07f, kutu.Y + hucre * 0.05f);

        string eksikler = string.Join(" ", durum.Uyarilar.Select(u => Gosterim.Kisa(u.Tur)).Distinct());
        if (eksikler.Length > 0 && !isaretli)
        {
            var alt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far };
            g.DrawString(eksikler, eksikYazisi, soluk, RectangleF.Inflate(kutu, -2, -hucre * 0.06f), alt);
        }
    }

    /// <summary>Mavi çerçeve ve altta miktar etiketi.</summary>
    private static void IsaretCiz(Graphics g, RectangleF kutu, float hucre, float yaricap, string etiket, Font yaziTipi)
    {
        using (var yol = OzetKarti.YuvarlakYol(RectangleF.Inflate(kutu, -1, -1), yaricap))
        using (var kalem = new Pen(Gosterim.Su, Math.Max(3, hucre * 0.055f)))
            g.DrawPath(kalem, yol);

        using var kalin = new Font(yaziTipi, FontStyle.Bold);
        var boyut = g.MeasureString(etiket, kalin);
        var hap = new RectangleF(kutu.X + (kutu.Width - boyut.Width - 12) / 2, kutu.Bottom - boyut.Height - hucre * 0.07f,
            boyut.Width + 12, boyut.Height + 2);
        using (var yol = OzetKarti.YuvarlakYol(hap, hap.Height / 2))
        using (var zemin = new SolidBrush(Gosterim.Su))
            g.FillPath(zemin, yol);
        var orta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(etiket, kalin, Brushes.White, hap, orta);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var durum = Bul(e.Location);
        if (durum?.Parsel.Id == _uzerindekiParselId) return;
        _uzerindekiParselId = durum?.Parsel.Id;
        Cursor = durum == null ? Cursors.Default : Cursors.Hand;
        if (durum == null) _ipucu.HideHint();
        else _ipucu.ShowHint(Gosterim.Ozet(durum), MousePosition);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerindekiParselId = null;
        _ipucu.HideHint();
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (Bul(e.Location) is { } durum)
        {
            SeciliParselId = durum.Parsel.Id;
            ParselSecildi?.Invoke(this, durum);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _ipucu.Dispose();
        base.Dispose(disposing);
    }

    private ParselDurumu? Bul(Point nokta) => _durumlar.FirstOrDefault(d => Hucre(d.Parsel).Contains(nokta));

    private RectangleF TarlaAlani()
    {
        float kenar = Math.Min(ClientSize.Width, ClientSize.Height) - 2 * Kenarlik;
        return new RectangleF((ClientSize.Width - kenar) / 2, (ClientSize.Height - kenar) / 2, kenar, kenar);
    }

    private RectangleF Hucre(Parsel parsel)
    {
        var alan = TarlaAlani();
        float boy = alan.Width / Boyut;
        return new RectangleF(alan.X + parsel.Sutun * boy + Bosluk, alan.Y + parsel.Satir * boy + Bosluk,
            boy - 2 * Bosluk, boy - 2 * Bosluk);
    }
}
