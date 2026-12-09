using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using AkilliTarim.Core.Modeller;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Kontroller;

/// <summary>Tarlayı parsel ızgarası olarak çizer; parsel rengi verim puanını gösterir.</summary>
public class TarlaHaritasi : XtraUserControl
{
    private const float Kenarlik = 10;
    private const float Bosluk = 3;

    private List<ParselDurumu> _durumlar = [];
    private int? _seciliParselId;
    private int? _uzerindekiParselId;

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

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var alan = TarlaAlani();
        if (alan.Width < 60) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using (var toprak = new SolidBrush(Color.FromArgb(109, 76, 65)))
            g.FillRectangle(toprak, alan);

        float hucre = alan.Width / Boyut;
        // Piksel cinsinden yazı boyutu: ekran ölçeklemesinden bağımsız olarak hücreye sığar.
        using var numaraYazisi = new Font(Font.FontFamily, Math.Max(9, hucre * 0.14f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var puanYazisi = new Font(Font.FontFamily, Math.Max(11, hucre * 0.28f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var eksikYazisi = new Font(Font.FontFamily, Math.Max(9, hucre * 0.13f), FontStyle.Regular, GraphicsUnit.Pixel);

        foreach (var durum in _durumlar)
            HucreCiz(g, durum, numaraYazisi, puanYazisi, eksikYazisi);
    }

    private void HucreCiz(Graphics g, ParselDurumu durum, Font numaraYazisi, Font puanYazisi, Font eksikYazisi)
    {
        var kutu = Hucre(durum.Parsel);
        var renk = Gosterim.PuanRengi(durum.VerimPuani);
        if (durum.Parsel.Id == _uzerindekiParselId) renk = ControlPaint.Light(renk, 0.3f);
        var yaziRengi = renk.GetBrightness() > 0.6f || durum.VerimPuani is >= 50 and < 80 ? Color.Black : Color.White;

        using (var firca = new SolidBrush(renk)) g.FillRectangle(firca, kutu);
        if (durum.Parsel.Id == _seciliParselId)
        {
            using var kalem = new Pen(Color.FromArgb(25, 118, 210), 5);
            g.DrawRectangle(kalem, kutu.X + 2.5f, kutu.Y + 2.5f, kutu.Width - 5, kutu.Height - 5);
        }

        using var yazi = new SolidBrush(yaziRengi);
        g.DrawString($"#{durum.Parsel.Numara}", numaraYazisi, yazi, kutu.X + 4, kutu.Y + 3);

        var orta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(durum.VerimPuani.ToString(), puanYazisi, yazi, kutu, orta);

        string eksikler = string.Join(" ", durum.Uyarilar.Select(u => Gosterim.Kisa(u.Tur)).Distinct());
        if (eksikler.Length > 0)
        {
            var alt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far };
            g.DrawString(eksikler, eksikYazisi, yazi, RectangleF.Inflate(kutu, -2, -3), alt);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var durum = Bul(e.Location);
        if (durum?.Parsel.Id == _uzerindekiParselId) return;
        _uzerindekiParselId = durum?.Parsel.Id;
        Cursor = durum == null ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerindekiParselId = null;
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
