using Microsoft.EntityFrameworkCore;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.DataAccess.Context;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.DataAccess.Concrete;

public class EfBildirimRepository : EfGenericRepository<Bildirim>, IBildirimRepository
{
    public EfBildirimRepository(YasliBakimDbContext context) : base(context)
    {
    }

    // IX_Bildirim_Durum_Sonraki indeksini kullanır.
    public Task<List<Bildirim>> GetGonderilecekAsync(DateTime simdi, int enFazla) =>
        _dbSet
            .Include(b => b.Olay).ThenInclude(o => o.Yasli)
            .Include(b => b.Bakici)
            .Where(b => b.Durum == BildirimDurumu.Bekliyor && b.SonrakiDenemeZamani <= simdi)
            .OrderBy(b => b.SonrakiDenemeZamani)
            .Take(enFazla)
            .ToListAsync();
}
