using YasliBakim.Entities.Concrete;

namespace YasliBakim.DataAccess.Abstract;

public interface IBildirimRepository : IGenericRepository<Bildirim>
{
    // Gönderim sırası gelmiş bekleyen bildirimler (en eskisi önce), olay + yaşlı + alıcıyla birlikte.
    // Durumları güncelleneceği için izlenen (tracked) nesneler döner.
    Task<List<Bildirim>> GetGonderilecekAsync(DateTime simdi, int enFazla);
}
