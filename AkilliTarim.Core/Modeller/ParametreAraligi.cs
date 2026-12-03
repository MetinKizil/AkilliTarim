namespace AkilliTarim.Core.Modeller;

/// <summary>Zeytin için bir ölçüm türünün ideal aralığı.</summary>
public class ParametreAraligi
{
    public int Id { get; set; }
    public OlcumTuru Tur { get; set; }
    public double Min { get; private set; }
    public double Max { get; private set; }
    public string Birim { get; set; } = "";

    public double Orta => (Min + Max) / 2;
    public double Genislik => Max - Min;

    private ParametreAraligi() { }

    public ParametreAraligi(OlcumTuru tur, double min, double max, string birim)
    {
        Tur = tur;
        Birim = birim;
        SinirlariAyarla(min, max);
    }

    public void SinirlariAyarla(double min, double max)
    {
        if (min < 0 || max <= min)
            throw new ArgumentException("Alt sınır 0 veya büyük, üst sınır alt sınırdan büyük olmalı.");
        Min = min;
        Max = max;
    }

    /// <summary>Değer aralığın ne kadar dışında (aralık genişliğine oranla). İçindeyse 0.</summary>
    public double SapmaOrani(double deger)
    {
        if (deger < Min) return (Min - deger) / Genislik;
        if (deger > Max) return (deger - Max) / Genislik;
        return 0;
    }
}
