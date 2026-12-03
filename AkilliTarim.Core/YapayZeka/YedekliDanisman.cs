using System.Text.Json;
using AkilliTarim.Core.Modeller;

namespace AkilliTarim.Core.YapayZeka;

/// <summary>Önce asıl danışmanı dener; ulaşılamazsa yedeğe geçer ve nedenini bildirir.</summary>
public class YedekliDanisman(ITarlaDanismani asil, ITarlaDanismani yedek) : ITarlaDanismani
{
    public async Task<AnalizSonucu> AnalizEtAsync(IReadOnlyList<ParselDurumu> durumlar, IReadOnlyList<Gozlem> gozlemler,
        CancellationToken iptal = default)
    {
        try
        {
            return await asil.AnalizEtAsync(durumlar, gozlemler, iptal);
        }
        catch (Exception hata) when (hata is HttpRequestException or JsonException or InvalidOperationException
                                     || (hata is TaskCanceledException && !iptal.IsCancellationRequested))
        {
            var sonuc = await yedek.AnalizEtAsync(durumlar, gozlemler, iptal);
            return sonuc with { Kaynak = $"{sonuc.Kaynak} (yapay zekaya ulaşılamadı: {hata.Message})" };
        }
    }
}
