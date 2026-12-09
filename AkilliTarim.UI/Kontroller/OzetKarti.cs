using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Kontroller;

/// <summary>Üstteki özet kartı: başlık, büyük değer ve kısa açıklama.</summary>
public class OzetKarti : XtraUserControl
{
    private readonly string _baslik;
    private string _deger = "-";
    private string _aciklama = "";
    private Color _renk = Gosterim.Notr;

    public OzetKarti(string baslik)
    {
        _baslik = baslik;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
    }

    public void Ayarla(string deger, string aciklama, Color renk)
    {
        _deger = deger;
        _aciklama = aciklama;
        _renk = renk;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var kart = new RectangleF(4, 4, Width - 9, Height - 9);
        using (var yol = Yuvarlak(kart, 8))
        using (var zemin = new SolidBrush(Color.White))
        using (var kenar = new Pen(Color.FromArgb(222, 226, 230)))
        {
            g.FillPath(zemin, yol);
            g.DrawPath(kenar, yol);
        }
        using (var serit = new SolidBrush(_renk))
            g.FillRectangle(serit, kart.X + 1, kart.Y + 10, 5, kart.Height - 20);

        float x = kart.X + 18, olcek = DeviceDpi / 96f;
        using var baslikYazisi = new Font("Segoe UI", 9.5f);
        using var degerYazisi = new Font("Segoe UI Semibold", 19f);
        using var aciklamaYazisi = new Font("Segoe UI", 8.5f);
        using var gri = new SolidBrush(Color.FromArgb(110, 117, 125));
        using var renkli = new SolidBrush(_renk);

        g.DrawString(_baslik, baslikYazisi, gri, x, kart.Y + 8 * olcek);
        g.DrawString(_deger, degerYazisi, renkli, x - 2, kart.Y + 26 * olcek);
        g.DrawString(_aciklama, aciklamaYazisi, gri, x, kart.Bottom - 22 * olcek);
    }

    private static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
    {
        float d = yaricap * 2;
        var yol = new GraphicsPath();
        yol.AddArc(r.X, r.Y, d, d, 180, 90);
        yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    internal static GraphicsPath YuvarlakYol(RectangleF r, float yaricap) => Yuvarlak(r, yaricap);
}
