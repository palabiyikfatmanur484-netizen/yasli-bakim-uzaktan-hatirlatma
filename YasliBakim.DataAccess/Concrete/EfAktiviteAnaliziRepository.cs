using Microsoft.EntityFrameworkCore;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.DataAccess.Context;
using YasliBakim.Entities.Concrete;

namespace YasliBakim.DataAccess.Concrete;

public class EfAktiviteAnaliziRepository : EfGenericRepository<AktiviteAnalizi>, IAktiviteAnaliziRepository
{
    public EfAktiviteAnaliziRepository(YasliBakimDbContext context) : base(context)
    {
    }

    public Task<Dictionary<int, DateTime>> GetSonAnalizZamanlariAsync() =>
        _dbSet
            .GroupBy(a => a.YasliId)
            .Select(g => new { YasliId = g.Key, Son = g.Max(a => a.AnalizZamani) })
            .ToDictionaryAsync(x => x.YasliId, x => x.Son);

    public async Task<List<AktiviteAnalizi>> GetSonAnalizlerAsync(IReadOnlyCollection<int> yasliIdler)
    {
        // IX_AktiviteAnalizi_Yasli_Zaman: önce en yeni zamanlar, sonra o satırlar.
        var sonIdler = await _dbSet
            .Where(a => yasliIdler.Contains(a.YasliId))
            .GroupBy(a => a.YasliId)
            .Select(g => g.OrderByDescending(a => a.AnalizZamani).ThenByDescending(a => a.Id).Select(a => a.Id).First())
            .ToListAsync();
        return await _dbSet.Where(a => sonIdler.Contains(a.Id)).AsNoTracking().ToListAsync();
    }
}
