using YasliBakim.Entities.Concrete;

namespace YasliBakim.Business.Abstract;

public interface IOlayService
{
    Task<List<Olay>> AcikOlaylarAsync(int? bakiciId = null);
    Task<Olay?> GetirAsync(int id);
    // Son 5 dk içinde açık bir acil olay varsa yenisi açılmaz, mevcut olay döner.
    Task<Olay> AcilButonAsync(int yasliId, string? aciklama = null);
    // Görüldü / çözüldü: yalnızca yaşlıya atanmış bakıcı (değilse UnauthorizedAccessException).
    Task GorulduIsaretleAsync(int olayId, int bakiciId);
    Task CozulduIsaretleAsync(int olayId, int bakiciId);
    Task SilAsync(int id);
}
