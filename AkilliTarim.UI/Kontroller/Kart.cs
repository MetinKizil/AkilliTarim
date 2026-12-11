using System.Drawing.Drawing2D;
using AkilliTarim.UI.Sayfalar;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace AkilliTarim.UI.Kontroller;

/// <summary>İnce kenarlı, köşeleri yuvarlatılmış kutu. Yapılacak işleri ve danışman özetini taşır.</summary>
public class Kart : XtraUserControl
{
    private Color _zemin = Color.White;

    public Kart()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        Padding = Tasarim.P(12, 10, 12, 10);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color Zemin
    {
        get => _zemin;
        set { _zemin = value; Invalidate(); }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor is { A: 255 } arka ? arka : Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var alan = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var yol = YuvarlakYol(alan, Tasarim.P(8));
        using var firca = new SolidBrush(_zemin);
        using var kalem = new Pen(Tasarim.Kenar);
        g.FillPath(firca, yol);
        g.DrawPath(kalem, yol);
    }

    internal static GraphicsPath YuvarlakYol(RectangleF r, float yaricap)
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

    /// <summary>
    /// İş kartı: solda simge, ortada başlık ve açıklama, sağda işi yapan düğme.
    /// Yükseklik metne göre ayarlanır; uzun açıklama kesilmez, alt satıra geçer.
    /// </summary>
    public static Kart Is(SvgImage simge, string baslik, string aciklama, string? dugmeYazisi, Action? tiklandi, bool birincil = false)
    {
        var kart = new Kart { Dock = DockStyle.Top };
        var resim = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Left,
            Width = Tasarim.P(32),
            Height = Tasarim.P(22),
            ImageAlignToText = ImageAlignToText.None,
            BackColor = Color.Transparent
        };
        resim.ImageOptions.SvgImage = simge;
        resim.ImageOptions.SvgImageSize = new Size(Tasarim.P(20), Tasarim.P(20));
        resim.ImageOptions.Alignment = ContentAlignment.TopLeft;

        var yazi = Tasarim.Etiket($"<b>{baslik}</b><br><color={Gosterim.Hex(Tasarim.Ikincil)}>{aciklama}</color>", html: true);
        yazi.BackColor = Color.Transparent;
        var orta = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        orta.Controls.Add(yazi);

        kart.Controls.Add(orta);
        kart.Controls.Add(resim);
        SimpleButton? dugme = null;
        if (dugmeYazisi != null && tiklandi != null)
        {
            dugme = Tasarim.Dugme(dugmeYazisi, null, tiklandi, birincil);
            var sag = new Panel { Dock = DockStyle.Right, BackColor = Color.Transparent, Width = dugme.PreferredSize.Width + Tasarim.P(12) };
            sag.Controls.Add(dugme);
            sag.Layout += (_, _) => dugme.Location = new Point(sag.Width - dugme.Width, (sag.Height - dugme.Height) / 2);
            kart.Controls.Add(sag);
        }
        // Metin genişliğe göre satır sayısını değiştirdikçe kart boyu da uyar.
        yazi.SizeChanged += (_, _) =>
            kart.Height = Math.Max(yazi.Height, dugme?.Height ?? 0) + kart.Padding.Vertical + Tasarim.P(2);
        kart.Height = Tasarim.P(64);
        return kart;
    }
}
