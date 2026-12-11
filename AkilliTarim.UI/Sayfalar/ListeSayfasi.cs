using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>
/// Parsele göre süzülebilen kayıt listesi (işlem geçmişi, saha notları). Alt sınıflar yalnızca
/// satırları ve düğmeleri verir; süzgeç, tablo ve yenileme burada ortaktır.
/// </summary>
public abstract class ListeSayfasi<TSatir> : Sayfa where TSatir : class
{
    private readonly ComboBoxEdit _suzgec = new();
    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private bool _dolduruluyor;

    protected GridView Gorunum { get; }

    private record ParselSecenegi(int? Id, int Numara)
    {
        public override string ToString() => Id == null ? "Tüm parseller" : $"Parsel {Numara}";
    }

    protected ListeSayfasi(TarlaOturumu oturum, string baslik, string aciklama, string bosMetin) : base(oturum, baslik, aciklama)
    {
        Gorunum = Tasarim.TabloKur(_tablo, bosMetin);
        _suzgec.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _suzgec.Width = Tasarim.P(170);
        _suzgec.Properties.Appearance.Font = new Font(Tasarim.Yazi, 9.75f);
        _suzgec.SelectedIndexChanged += (_, _) => { if (!_dolduruluyor) Doldur(); };
        BaslikDugmeleri.Controls.Add(_suzgec);
        var etiket = Tasarim.Etiket("Göster:", renk: Tasarim.Ikincil);
        etiket.AutoSizeMode = LabelAutoSizeMode.Default;
        BaslikDugmeleri.Controls.Add(etiket);
        foreach (Control c in BaslikDugmeleri.Controls)
        {
            c.Dock = DockStyle.None;
            c.Margin = Tasarim.P(Tasarim.OgeArasi, 6, 0, 0);
        }

        Oturum.Yenilendi += () => { SuzgeciDoldur(); Doldur(); };
    }

    /// <summary>Tablonun altına düğme satırı ekler.</summary>
    protected void Kur(params Control[] dugmeler)
    {
        var alt = Tasarim.DugmeSiras(false, dugmeler);
        alt.Dock = DockStyle.Bottom;
        alt.Padding = Tasarim.P(0, 12, 0, 0);
        Icerik.Controls.Add(_tablo);
        Icerik.Controls.Add(alt);
    }

    /// <summary>Süzgeçte seçili parselin kimliği; "Tüm parseller" ise null.</summary>
    protected int? SuzulenParselId => (_suzgec.SelectedItem as ParselSecenegi)?.Id;

    protected TSatir? Secili => Gorunum.GetFocusedRow() as TSatir;

    protected abstract IEnumerable<TSatir> Satirlar(int? parselId);

    public override void Acildi() => Doldur();

    protected void Doldur()
    {
        try
        {
            _tablo.DataSource = Satirlar(SuzulenParselId).ToList();
        }
        catch (Exception hata)
        {
            Hata($"Liste yüklenemedi: {hata.Message}");
        }
    }

    private void SuzgeciDoldur()
    {
        _dolduruluyor = true;
        int? secili = SuzulenParselId;
        _suzgec.Properties.Items.BeginUpdate();
        _suzgec.Properties.Items.Clear();
        _suzgec.Properties.Items.Add(new ParselSecenegi(null, 0));
        foreach (var d in Oturum.Durumlar.OrderBy(d => d.Parsel.Numara))
            _suzgec.Properties.Items.Add(new ParselSecenegi(d.Parsel.Id, d.Parsel.Numara));
        _suzgec.Properties.Items.EndUpdate();
        _suzgec.SelectedItem = _suzgec.Properties.Items.Cast<ParselSecenegi>().FirstOrDefault(s => s.Id == secili)
                               ?? _suzgec.Properties.Items[0];
        _dolduruluyor = false;
    }
}
