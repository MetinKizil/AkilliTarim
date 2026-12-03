namespace AkilliTarim.Core.Modeller;

/// <summary>Çiftçinin bir parsel için tuttuğu saha notu (hastalık, budama, hasat vb.).</summary>
public class Gozlem
{
    public const int EnUzun = 500;
    private string _aciklama = "";

    public int Id { get; set; }
    public int ParselId { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;

    public string Aciklama
    {
        get => _aciklama;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Gözlem açıklaması boş olamaz.");
            if (value.Trim().Length > EnUzun)
                throw new ArgumentException($"Gözlem açıklaması en fazla {EnUzun} karakter olabilir.");
            _aciklama = value.Trim();
        }
    }
}
