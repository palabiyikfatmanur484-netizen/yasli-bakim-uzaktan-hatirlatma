using Microsoft.EntityFrameworkCore;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.DataAccess.Context;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.DataAccess.Concrete;

public class EfOlayRepository : EfGenericRepository<Olay>, IOlayRepository
{
    public EfOlayRepository(YasliBakimDbContext context) : base(context)
    {
    }

    // IX_Olay_Durum_Seviye indeksini kullanır.
    public Task<List<Olay>> GetAcikOlaylarAsync(int? bakiciId = null, int? yasliId = null, OlayTuru? tur = null, OlaySeviyesi? enAzSeviye = null)
    {
        var sorgu = _dbSet
            .Include(o => o.Yasli)
            .Include(o => o.IlgilenenBakici)
            .Include(o => o.Bildirimler)        // Hafta 9: panelde bildirim durumu gösterilir
            .Where(o => o.Durum != OlayDurumu.Cozuldu);

        if (bakiciId is not null)
            sorgu = sorgu.Where(o => o.Yasli.Bakicilar.Any(yb => yb.BakiciId == bakiciId));
        // Filtreler sahiplik filtresinin üstüne eklenir: adres çubuğuna başka bakıcının yaşlısı yazılsa da sonuç boş döner.
        if (yasliId is not null)
            sorgu = sorgu.Where(o => o.YasliId == yasliId);
        if (tur is not null)
            sorgu = sorgu.Where(o => o.Tur == tur);
        if (enAzSeviye is not null)
            sorgu = sorgu.Where(o => o.Seviye >= enAzSeviye);

        return sorgu
            .OrderByDescending(o => o.Seviye).ThenByDescending(o => o.OlusmaZamani)
            .AsNoTracking()
            .ToListAsync();
    }

    // IX_Olay_Yasli_Zaman indeksini kullanır.
    public Task<Dictionary<int, DateTime>> GetSonOlayZamanlariAsync(OlayTuru tur) =>
        _dbSet
            .Where(o => o.Tur == tur)
            .GroupBy(o => o.YasliId)
            .Select(g => new { YasliId = g.Key, Son = g.Max(o => o.OlusmaZamani) })
            .ToDictionaryAsync(x => x.YasliId, x => x.Son);
}
