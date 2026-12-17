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

    public async Task<(List<Bildirim> Kayitlar, int Toplam)> GetGecmisAsync(BildirimSorgusu sorgu, IReadOnlyCollection<int>? yasliIdler, int atla, int al)
    {
        // Hafta 13: SQL Server negatif OFFSET'i reddeder, SQLite (testler) sessizce 0 sayar. Aynı kural burada da
        // uygulanır ki bu tür hata testte de görünsün (bkz. docs/HataAyiklamaRaporu.md).
        ArgumentOutOfRangeException.ThrowIfNegative(atla);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(al);
        var q = _dbSet.AsQueryable();
        if (yasliIdler is not null)
            q = q.Where(b => yasliIdler.Contains(b.Olay.YasliId));
        if (sorgu.YasliId is { } yasliId)
            q = q.Where(b => b.Olay.YasliId == yasliId);
        if (sorgu.Durum is { } durum)
            q = q.Where(b => b.Durum == durum);
        if (sorgu.Baslangic is { } bas)
            q = q.Where(b => b.OlusturmaTarihi >= bas);
        if (sorgu.Bitis is { } bit)
            q = q.Where(b => b.OlusturmaTarihi < bit);

        var toplam = await q.CountAsync();
        var kayitlar = await q
            .Include(b => b.Olay).ThenInclude(o => o.Yasli)
            .Include(b => b.Bakici)
            .OrderByDescending(b => b.OlusturmaTarihi).ThenByDescending(b => b.Id)
            .Skip(atla).Take(al)
            .AsNoTracking()
            .ToListAsync();
        return (kayitlar, toplam);
    }

    // Tek SQL DELETE (nesneler belleğe alınmaz). Bekleyen bildirim ne kadar eski olursa olsun silinmez.
    public Task<int> EskileriSilAsync(DateTime sinir) =>
        _dbSet.Where(b => b.OlusturmaTarihi < sinir && b.Durum != BildirimDurumu.Bekliyor).ExecuteDeleteAsync();
}
