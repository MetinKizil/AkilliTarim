using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.YapayZeka;

public record AnalizSonucu(string Metin, string Kaynak);

/// <summary>Tarlanın tamamını inceleyip yorum üreten danışman.</summary>
public interface ITarlaDanismani
{
    Task<AnalizSonucu> AnalizEtAsync(IReadOnlyList<ParselDurumu> durumlar, IReadOnlyList<Gozlem> gozlemler,
        CancellationToken iptal = default);
}
