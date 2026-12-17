using YasliBakim.Business.Entegrasyon;
using YasliBakim.Entities.Concrete;

namespace YasliBakim.Business.Abstract;

public interface IOlayService
{
    Task<List<Olay>> AcikOlaylarAsync(int? bakiciId = null);
    Task<Olay?> GetirAsync(int id);
    // Son 5 dk içinde açık bir acil olay varsa yenisi açılmaz, mevcut olay döner.
    // Hafta 9: konum isteğe bağlı; geçersiz konum atılır, alarm yine açılır. Atanmış her yakın için bildirim kaydı oluşur.
    Task<Olay> AcilButonAsync(int yasliId, string? aciklama = null, KonumBilgisi? konum = null);
    // Görüldü / çözüldü: yalnızca yaşlıya atanmış bakıcı (değilse UnauthorizedAccessException).
    Task GorulduIsaretleAsync(int olayId, int bakiciId);
    Task CozulduIsaretleAsync(int olayId, int bakiciId);
    Task SilAsync(int id);
}
