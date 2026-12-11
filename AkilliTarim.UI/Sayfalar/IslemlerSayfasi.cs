using AkilliTarim.Core.Modeller;
using AkilliTarim.UI.Formlar;
using DevExpress.Data;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliTarim.UI.Sayfalar;

/// <summary>
/// Sulama ve takviye: ideal alt sınırın altına düşen tüm değerler için önerilen müdahaleler, işleme göre gruplu.
/// Bir işlemi tüm parsellere toplu uygulamak veya tek parselde miktarı ayarlamak buradan yapılır.
/// </summary>
public class IslemlerSayfasi : Sayfa
{
    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private readonly GridView _gorunum;

    public IslemlerSayfasi(TarlaOturumu oturum)
        : base(oturum, "Sulama ve takviye",
            "Miktarlar, değeri ideal aralığın ortasına getirecek şekilde hesaplanır. Toplu uygulamada parseller haritada işaretlenir, onayınızla uygulanır.")
    {
        _gorunum = Tasarim.TabloKur(_tablo, "Şu an sulama veya takviye gereken parsel yok.");
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsBehavior.AutoExpandAllGroups = true;
        _gorunum.DoubleClick += (_, _) => TekParsel();
        _gorunum.GroupFormat = "{1}     {2}";
        // Gruplar ölçüm sırasıyla dizilir: önce sulama, sonra mineraller.
        _gorunum.CustomColumnSort += (_, e) =>
        {
            if (e.Column.FieldName != nameof(OneriSatiri.Islem) || e.RowObject1 is not OneriSatiri a || e.RowObject2 is not OneriSatiri b) return;
            e.Result = a.Tur.CompareTo(b.Tur);
            e.Handled = true;
        };

        var alt = Tasarim.DugmeSiras(false,
            Tasarim.Dugme("Bu işlemi toplu uygula", Simgeler.Damla, TopluUygula, birincil: true),
            Tasarim.Dugme("Tek parsel: miktarı ayarla", Simgeler.Kalem, TekParsel));
        alt.Dock = DockStyle.Bottom;
        alt.Padding = Tasarim.P(0, 12, 0, 0);

        Icerik.Controls.Add(_tablo);
        Icerik.Controls.Add(alt);

        Oturum.Yenilendi += Doldur;
    }

    private void Doldur()
    {
        var durumlar = Oturum.Durumlar.ToDictionary(d => d.Parsel.Id);
        var araliklar = Oturum.Araliklar.ToDictionary(a => a.Tur);
        var satirlar = Oturum.Yapilacaklar
            .Where(y => y.Uygulanabilir)
            .SelectMany(y => y.Oneriler)
            .Where(m => durumlar.ContainsKey(m.ParselId) && araliklar.ContainsKey(m.HedefTur))
            .Select(m =>
            {
                var a = araliklar[m.HedefTur];
                var d = durumlar[m.ParselId];
                return new OneriSatiri(Gosterim.IslemAdi(m.HedefTur), d.Parsel.Numara,
                    $"{d.Olcum.DegerAl(m.HedefTur):0.##} {a.Birim}".Trim(), $"{a.Min:0.##} - {a.Max:0.##} {a.Birim}".Trim(),
                    $"{m.Miktar:n0} {m.Birim}", m.HedefTur, m.ParselId);
            })
            .OrderBy(s => s.Tur).ThenBy(s => s.Parsel)
            .ToList();

        int odak = _gorunum.FocusedRowHandle;
        _tablo.DataSource = satirlar;
        if (_gorunum.Columns.Count > 0 && _gorunum.Columns[nameof(OneriSatiri.Islem)].GroupIndex < 0)
        {
            _gorunum.Columns[nameof(OneriSatiri.Islem)].SortMode = DevExpress.XtraGrid.ColumnSortMode.Custom;
            _gorunum.Columns[nameof(OneriSatiri.Islem)].GroupIndex = 0;
            _gorunum.GroupSummary.Add(SummaryItemType.Count, nameof(OneriSatiri.Parsel), null, "({0} parsel)");
        }
        _gorunum.ExpandAllGroups();
        if (odak != GridControl.InvalidRowHandle) _gorunum.FocusedRowHandle = odak;
    }

    private OneriSatiri? Secili() => _gorunum.GetFocusedRow() as OneriSatiri
        ?? (_gorunum.IsGroupRow(_gorunum.FocusedRowHandle) ? _gorunum.GetRow(_gorunum.GetChildRowHandle(_gorunum.FocusedRowHandle, 0)) as OneriSatiri : null);

    private void TopluUygula()
    {
        if (Secili() is not { } satir)
        {
            Bilgi("Önce listeden bir işlem seçin.", "Toplu işlem");
            return;
        }
        Oturum.TopluBaslat(satir.Tur);
        Oturum.Git(SayfaAdi.Bugun);
    }

    private void TekParsel()
    {
        if (Secili() is not { } satir || Oturum.Durumlar.FirstOrDefault(d => d.Parsel.Id == satir.ParselId) is not { } durum) return;
        PencereAc(() => new MudahaleFormu(Oturum.Servis, durum, Oturum.Araliklar, satir.Tur));
    }
}
