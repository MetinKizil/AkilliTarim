namespace AkilliTarim.Core.Modeller;

/// <summary>Tarladaki tek bir zeytin parseli.</summary>
public class Parsel
{
    private int _agacSayisi;

    public int Id { get; set; }
    public int Numara { get; set; }
    public int Satir { get; set; }
    public int Sutun { get; set; }
    public string Not { get; set; } = "";

    public int AgacSayisi
    {
        get => _agacSayisi;
        set => _agacSayisi = value >= 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Ağaç sayısı negatif olamaz.");
    }

    public List<SensorOlcum> Olcumler { get; set; } = [];
    public List<Mudahale> Mudahaleler { get; set; } = [];
    public List<Gozlem> Gozlemler { get; set; } = [];
}
