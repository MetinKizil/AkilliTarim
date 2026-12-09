using System.ComponentModel;
using System.Windows.Forms.Integration;
using System.Windows.Media.Media3D;
using AkilliTarim.Core.Modeller;
using W = System.Windows;
using WC = System.Windows.Controls;
using WI = System.Windows.Input;
using WM = System.Windows.Media;

namespace AkilliTarim.UI.Kontroller;

/// <summary>
/// Tarlanın döndürülüp yakınlaştırılabilen 3B görünümü. WPF Viewport3D, ElementHost ile forma yerleştirilir.
/// Sol tuşla sürükle: döndür, sağ tuşla sürükle: kaydır, tekerlek: yakınlaştır, tıkla: parsel seç.
/// </summary>
public class TarlaHaritasi3B : UserControl, ITarlaGorunumu
{
    private const int Boyut = 6;
    private const double Aralik = 1.15;          // parsel merkezleri arası mesafe
    private const double ParselBoyu = 1.0;
    private const double ParselKalinligi = 0.08;
    private const double SurukleEsigi = 4;
    private static readonly (double X, double Z)[] AgacKonumlari = [(-0.25, -0.25), (0.25, -0.25), (-0.25, 0.25), (0.25, 0.25)];

    private readonly WC.Viewport3D _sahne = new();
    private readonly PerspectiveCamera _kamera = new() { FieldOfView = 45 };
    private readonly WC.TextBlock _bilgi = new() { FontSize = 13, FontFamily = new WM.FontFamily("Segoe UI") };
    private readonly WC.Border _bilgiKutusu;
    private readonly Dictionary<GeometryModel3D, int> _modeldenParsel = [];
    private readonly Dictionary<int, (GeometryModel3D Zemin, GeometryModel3D Tac)> _parselModelleri = [];
    private readonly TranslateTransform3D _cerceveKonumu = new(0, -50, 0);
    private readonly Model3DGroup _isaretGrubu = new();
    private IReadOnlyDictionary<int, string>? _isaretler;

    private List<ParselDurumu> _durumlar = [];
    private int? _seciliParselId;
    private int? _uzerindekiParselId;

    private double _yatayAci, _dikeyAci, _uzaklik;
    private Point3D _hedef;
    private W.Point? _basilanNokta;
    private W.Point _sonNokta;
    private WI.MouseButton _basilanTus;
    private bool _surukleniyor;

    public event EventHandler<ParselDurumu>? ParselSecildi;

    public TarlaHaritasi3B()
    {
        _sahne.Camera = _kamera;
        var kok = new WC.Grid
        {
            Background = new WM.LinearGradientBrush(WM.Color.FromRgb(198, 222, 242), WM.Color.FromRgb(244, 248, 251), 90)
        };
        kok.Children.Add(_sahne);

        _bilgiKutusu = new WC.Border
        {
            Background = new WM.SolidColorBrush(WM.Color.FromArgb(235, 255, 255, 255)),
            CornerRadius = new W.CornerRadius(8),
            Padding = new W.Thickness(12, 8, 12, 8),
            Margin = new W.Thickness(14),
            HorizontalAlignment = W.HorizontalAlignment.Left,
            VerticalAlignment = W.VerticalAlignment.Top,
            Visibility = W.Visibility.Collapsed,
            IsHitTestVisible = false,
            Child = _bilgi
        };
        kok.Children.Add(_bilgiKutusu);
        kok.Children.Add(new WC.Border
        {
            Background = new WM.SolidColorBrush(WM.Color.FromArgb(215, 255, 255, 255)),
            CornerRadius = new W.CornerRadius(6),
            Padding = new W.Thickness(10, 5, 10, 5),
            Margin = new W.Thickness(14),
            HorizontalAlignment = W.HorizontalAlignment.Left,
            VerticalAlignment = W.VerticalAlignment.Bottom,
            IsHitTestVisible = false,
            Child = new WC.TextBlock
            {
                Text = "Sol tuşla sürükle: döndür    Sağ tuşla sürükle: kaydır    Tekerlek: yakınlaştır    Tıkla: parsel seç",
                FontFamily = new WM.FontFamily("Segoe UI"),
                Foreground = new WM.SolidColorBrush(WM.Color.FromRgb(70, 80, 90))
            }
        });

        kok.MouseDown += FareBasildi;
        kok.MouseMove += FareHareketEtti;
        kok.MouseUp += FareBirakildi;
        kok.MouseWheel += (_, e) => { Yakinlastir(e.Delta > 0 ? 0.9 : 1.1); e.Handled = true; };
        kok.MouseLeave += (_, _) => { if (_basilanNokta == null) UzerindekiniAyarla(null); };

        Controls.Add(new ElementHost { Dock = DockStyle.Fill, Child = kok });
        GorunumuSifirla();
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? SeciliParselId
    {
        get => _seciliParselId;
        set { _seciliParselId = value; CerceveyiTasi(); }
    }

    public void Guncelle(List<ParselDurumu> durumlar)
    {
        bool yeniTarla = durumlar.Count != _durumlar.Count || durumlar.Any(d => !_parselModelleri.ContainsKey(d.Parsel.Id));
        _durumlar = durumlar;
        if (yeniTarla) SahneyiKur();
        IsaretleriCiz();
        RenkleriGuncelle();
        CerceveyiTasi();
        if (_uzerindekiParselId != null) BilgiyiGoster();
    }

    public void Isaretle(IReadOnlyDictionary<int, string>? isaretler)
    {
        _isaretler = isaretler;
        IsaretleriCiz();
        RenkleriGuncelle();
    }

    public void GorunumuSifirla()
    {
        _yatayAci = 35;
        _dikeyAci = 50;
        _uzaklik = 17.5;
        _hedef = new Point3D(0, 0, 0);
        KamerayiGuncelle();
    }

    // ---------- Sahne ----------

    private void SahneyiKur()
    {
        _modeldenParsel.Clear();
        _parselModelleri.Clear();

        var grup = new Model3DGroup();
        grup.Children.Add(new AmbientLight(WM.Color.FromRgb(95, 95, 95)));
        grup.Children.Add(new DirectionalLight(WM.Color.FromRgb(235, 228, 212), new Vector3D(-0.6, -1, -0.45)));
        grup.Children.Add(new DirectionalLight(WM.Color.FromRgb(60, 64, 75), new Vector3D(0.5, -0.3, 0.8)));

        double tarlaBoyu = Boyut * Aralik + 0.35;
        var toprak = new MeshGeometry3D();
        Kutu(toprak, new Point3D(0, -0.15, 0), tarlaBoyu, 0.3, tarlaBoyu);
        grup.Children.Add(Model(toprak, Malzeme(Gosterim.Toprak)));

        var govdeler = new MeshGeometry3D();
        foreach (var durum in _durumlar)
        {
            var (x, z) = Merkez(durum.Parsel);
            var zeminAgi = new MeshGeometry3D();
            Kutu(zeminAgi, new Point3D(x, ParselKalinligi / 2, z), ParselBoyu, ParselKalinligi, ParselBoyu);

            var tacAgi = new MeshGeometry3D();
            foreach (var (dx, dz) in AgacKonumlari)
            {
                Kutu(govdeler, new Point3D(x + dx, ParselKalinligi + 0.12, z + dz), 0.06, 0.24, 0.06);
                Kure(tacAgi, new Point3D(x + dx, ParselKalinligi + 0.37, z + dz), 0.18);
            }

            var zemin = Model(zeminAgi, Malzeme(Color.Gray));
            var tac = Model(tacAgi, Malzeme(Color.Green));
            grup.Children.Add(zemin);
            grup.Children.Add(tac);
            _modeldenParsel[zemin] = durum.Parsel.Id;
            _modeldenParsel[tac] = durum.Parsel.Id;
            _parselModelleri[durum.Parsel.Id] = (zemin, tac);
        }
        grup.Children.Add(Model(govdeler, Malzeme(Color.FromArgb(92, 64, 51))));

        var cerceve = Model(CerceveAgi(), new MaterialGroup
        {
            Children = { new DiffuseMaterial(WM.Brushes.White), new EmissiveMaterial(new WM.SolidColorBrush(WM.Color.FromRgb(200, 200, 200))) }
        });
        cerceve.Transform = _cerceveKonumu;
        grup.Children.Add(cerceve);
        grup.Children.Add(_isaretGrubu);

        _sahne.Children.Clear();
        _sahne.Children.Add(new ModelVisual3D { Content = grup });
    }

    private void RenkleriGuncelle()
    {
        foreach (var durum in _durumlar)
        {
            if (!_parselModelleri.TryGetValue(durum.Parsel.Id, out var model)) continue;
            var renk = Gosterim.PuanRengi(durum.VerimPuani);
            if (durum.Parsel.Id == _uzerindekiParselId) renk = ControlPaint.Light(renk, 0.4f);
            else if (_isaretler != null && !_isaretler.ContainsKey(durum.Parsel.Id)) renk = ControlPaint.Light(renk, 1.1f); // toplu işlemde seçilmeyenler soluk
            model.Zemin.Material = model.Zemin.BackMaterial = Malzeme(renk);
            model.Tac.Material = model.Tac.BackMaterial = Malzeme(TacRengi(durum.VerimPuani));
        }
    }

    /// <summary>Sağlıklı ağaç koyu zeytin yeşili, verim düştükçe kuru sarımsı kahveye döner.</summary>
    private static Color TacRengi(int puan)
    {
        double t = Math.Clamp(puan / 100.0, 0, 1);
        int Karistir(int kuru, int saglikli) => (int)Math.Round(kuru + (saglikli - kuru) * t);
        return Color.FromArgb(Karistir(160, 72), Karistir(140, 108), Karistir(78, 38));
    }

    /// <summary>Toplu işlemde seçilen her parselin çevresine mavi, parlak bir çerçeve koyar.</summary>
    private void IsaretleriCiz()
    {
        _isaretGrubu.Children.Clear();
        if (_isaretler == null) return;
        var malzeme = new MaterialGroup
        {
            Children =
            {
                new DiffuseMaterial(new WM.SolidColorBrush(WM.Color.FromRgb(Gosterim.Su.R, Gosterim.Su.G, Gosterim.Su.B))),
                new EmissiveMaterial(new WM.SolidColorBrush(WM.Color.FromRgb(10, 70, 160)))
            }
        };
        foreach (var durum in _durumlar.Where(d => _isaretler.ContainsKey(d.Parsel.Id)))
        {
            var (x, z) = Merkez(durum.Parsel);
            var model = Model(CerceveAgi(), malzeme);
            model.Transform = new TranslateTransform3D(x, 0.01, z);
            _isaretGrubu.Children.Add(model);
        }
    }

    private void CerceveyiTasi()
    {
        var durum = _durumlar.FirstOrDefault(d => d.Parsel.Id == _seciliParselId);
        if (durum == null)
        {
            _cerceveKonumu.OffsetY = -50; // görünmez yere taşı
            return;
        }
        var (x, z) = Merkez(durum.Parsel);
        _cerceveKonumu.OffsetX = x;
        _cerceveKonumu.OffsetY = 0;
        _cerceveKonumu.OffsetZ = z;
    }

    private static (double X, double Z) Merkez(Parsel parsel) =>
        ((parsel.Sutun - (Boyut - 1) / 2.0) * Aralik, (parsel.Satir - (Boyut - 1) / 2.0) * Aralik);

    // ---------- Kamera ve fare ----------

    private void KamerayiGuncelle()
    {
        double yatay = _yatayAci * Math.PI / 180, dikey = _dikeyAci * Math.PI / 180;
        var konum = new Point3D(
            _hedef.X + _uzaklik * Math.Cos(dikey) * Math.Sin(yatay),
            _hedef.Y + _uzaklik * Math.Sin(dikey),
            _hedef.Z + _uzaklik * Math.Cos(dikey) * Math.Cos(yatay));
        _kamera.Position = konum;
        _kamera.LookDirection = _hedef - konum;
        _kamera.UpDirection = new Vector3D(0, 1, 0);
    }

    private void Yakinlastir(double oran)
    {
        _uzaklik = Math.Clamp(_uzaklik * oran, 3.5, 25);
        KamerayiGuncelle();
    }

    private void FareBasildi(object sender, WI.MouseButtonEventArgs e)
    {
        _basilanNokta = _sonNokta = e.GetPosition(_sahne);
        _basilanTus = e.ChangedButton;
        _surukleniyor = false;
        ((W.UIElement)sender).CaptureMouse();
    }

    private void FareHareketEtti(object sender, WI.MouseEventArgs e)
    {
        var nokta = e.GetPosition(_sahne);
        if (_basilanNokta is not { } basilan)
        {
            UzerindekiniAyarla(Bul(nokta));
            return;
        }

        if ((nokta - basilan).Length > SurukleEsigi) _surukleniyor = true;
        var fark = nokta - _sonNokta;
        _sonNokta = nokta;
        if (!_surukleniyor) return;

        if (_basilanTus == WI.MouseButton.Left)
        {
            _yatayAci -= fark.X * 0.4;
            _dikeyAci = Math.Clamp(_dikeyAci + fark.Y * 0.3, 8, 88);
        }
        else
        {
            // Kamerayı zemine paralel kaydır.
            var bakis = _kamera.LookDirection;
            var ileri = new Vector3D(bakis.X, 0, bakis.Z);
            ileri.Normalize();
            var sag = Vector3D.CrossProduct(ileri, new Vector3D(0, 1, 0));
            double hiz = _uzaklik * 0.0018;
            var yeni = _hedef + (-fark.X * sag + fark.Y * ileri) * hiz;
            double sinir = Boyut * Aralik / 2;
            _hedef = new Point3D(Math.Clamp(yeni.X, -sinir, sinir), 0, Math.Clamp(yeni.Z, -sinir, sinir));
        }
        KamerayiGuncelle();
    }

    private void FareBirakildi(object sender, WI.MouseButtonEventArgs e)
    {
        ((W.UIElement)sender).ReleaseMouseCapture();
        bool tiklama = !_surukleniyor && _basilanTus == WI.MouseButton.Left;
        _basilanNokta = null;
        _surukleniyor = false;
        if (!tiklama) return;

        var id = Bul(e.GetPosition(_sahne));
        var durum = _durumlar.FirstOrDefault(d => d.Parsel.Id == id);
        if (durum == null) return;
        SeciliParselId = durum.Parsel.Id;
        ParselSecildi?.Invoke(this, durum);
    }

    private void UzerindekiniAyarla(int? parselId)
    {
        if (parselId == _uzerindekiParselId) return;
        _uzerindekiParselId = parselId;
        RenkleriGuncelle();
        BilgiyiGoster();
    }

    private void BilgiyiGoster()
    {
        var durum = _durumlar.FirstOrDefault(d => d.Parsel.Id == _uzerindekiParselId);
        _bilgiKutusu.Visibility = durum == null ? W.Visibility.Collapsed : W.Visibility.Visible;
        if (durum != null) _bilgi.Text = Gosterim.Ozet(durum);
    }

    /// <summary>Fare altındaki parseli ışın testiyle bulur (en yakın model önce gelir).</summary>
    private int? Bul(W.Point nokta)
    {
        int? bulunan = null;
        WM.VisualTreeHelper.HitTest(_sahne, null, sonuc =>
        {
            if (sonuc is RayMeshGeometry3DHitTestResult isin && isin.ModelHit is GeometryModel3D model
                && _modeldenParsel.TryGetValue(model, out int id))
            {
                bulunan = id;
                return WM.HitTestResultBehavior.Stop;
            }
            return WM.HitTestResultBehavior.Continue;
        }, new WM.PointHitTestParameters(nokta));
        return bulunan;
    }

    // ---------- Geometri yardımcıları ----------

    private static GeometryModel3D Model(MeshGeometry3D ag, Material malzeme) =>
        new(ag, malzeme) { BackMaterial = malzeme };

    private static Material Malzeme(Color renk)
    {
        var grup = new MaterialGroup();
        grup.Children.Add(new DiffuseMaterial(new WM.SolidColorBrush(WM.Color.FromRgb(renk.R, renk.G, renk.B))));
        grup.Children.Add(new SpecularMaterial(new WM.SolidColorBrush(WM.Color.FromRgb(35, 35, 35)), 25));
        grup.Freeze();
        return grup;
    }

    private static void Kutu(MeshGeometry3D ag, Point3D m, double en, double boy, double derinlik)
    {
        double x0 = m.X - en / 2, x1 = m.X + en / 2, y0 = m.Y - boy / 2, y1 = m.Y + boy / 2, z0 = m.Z - derinlik / 2, z1 = m.Z + derinlik / 2;
        Yuz(ag, new(0, 1, 0), new(x0, y1, z0), new(x0, y1, z1), new(x1, y1, z1), new(x1, y1, z0));
        Yuz(ag, new(0, -1, 0), new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), new(x0, y0, z1));
        Yuz(ag, new(0, 0, 1), new(x0, y0, z1), new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1));
        Yuz(ag, new(0, 0, -1), new(x0, y0, z0), new(x0, y1, z0), new(x1, y1, z0), new(x1, y0, z0));
        Yuz(ag, new(1, 0, 0), new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1), new(x1, y0, z1));
        Yuz(ag, new(-1, 0, 0), new(x0, y0, z0), new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0));
    }

    private static void Yuz(MeshGeometry3D ag, Vector3D normal, Point3D a, Point3D b, Point3D c, Point3D d)
    {
        int i = ag.Positions.Count;
        foreach (var p in new[] { a, b, c, d })
        {
            ag.Positions.Add(p);
            ag.Normals.Add(normal);
        }
        Ucgen(ag, i, i + 1, i + 2, normal);
        Ucgen(ag, i, i + 2, i + 3, normal);
    }

    private static void Kure(MeshGeometry3D ag, Point3D m, double yaricap, int dilim = 10, int kat = 7)
    {
        int bas = ag.Positions.Count;
        for (int i = 0; i <= kat; i++)
        {
            double teta = Math.PI * i / kat;
            for (int j = 0; j <= dilim; j++)
            {
                double fi = 2 * Math.PI * j / dilim;
                var n = new Vector3D(Math.Sin(teta) * Math.Cos(fi), Math.Cos(teta), Math.Sin(teta) * Math.Sin(fi));
                ag.Positions.Add(m + n * yaricap);
                ag.Normals.Add(n);
            }
        }
        for (int i = 0; i < kat; i++)
        for (int j = 0; j < dilim; j++)
        {
            int a = bas + i * (dilim + 1) + j, b = a + dilim + 1;
            var disari = ag.Positions[a] - m;
            Ucgen(ag, a, a + 1, b, disari);
            Ucgen(ag, a + 1, b + 1, b, disari);
        }
    }

    /// <summary>Üçgeni, ön yüzü dışarı bakacak sırayla ekler (WPF saat yönünün tersini ön yüz sayar).</summary>
    private static void Ucgen(MeshGeometry3D ag, int a, int b, int c, Vector3D disari)
    {
        var pa = ag.Positions[a];
        var dik = Vector3D.CrossProduct(ag.Positions[b] - pa, ag.Positions[c] - pa);
        if (Vector3D.DotProduct(dik, disari) >= 0) { ag.TriangleIndices.Add(a); ag.TriangleIndices.Add(b); ag.TriangleIndices.Add(c); }
        else { ag.TriangleIndices.Add(a); ag.TriangleIndices.Add(c); ag.TriangleIndices.Add(b); }
    }

    private static MeshGeometry3D CerceveAgi()
    {
        var ag = new MeshGeometry3D();
        double dis = ParselBoyu + 0.1, kalin = 0.07, y = ParselKalinligi + 0.03, kenar = dis / 2 - kalin / 2;
        Kutu(ag, new Point3D(0, y, -kenar), dis, 0.06, kalin);
        Kutu(ag, new Point3D(0, y, kenar), dis, 0.06, kalin);
        Kutu(ag, new Point3D(-kenar, y, 0), kalin, 0.06, dis);
        Kutu(ag, new Point3D(kenar, y, 0), kalin, 0.06, dis);
        return ag;
    }
}
