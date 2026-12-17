using YasliBakim.Business.Entegrasyon;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Abstract;

public interface IOlayService
{
    // Filtreler (Hafta 10) isteğe bağlıdır; bakiciId verilirse sonuç her zaman o bakıcının yaşlılarıyla sınırlıdır.
    Task<List<Olay>> AcikOlaylarAsync(int? bakiciId = null, int? yasliId = null, OlayTuru? tur = null, OlaySeviyesi? enAzSeviye = null);
    Task<Olay?> GetirAsync(int id);
    // Son 5 dk içinde açık bir acil olay varsa yenisi açılmaz, mevcut olay döner.
    // Hafta 9: konum isteğe bağlı; geçersiz konum atılır, alarm yine açılır. Atanmış her yakın için bildirim kaydı oluşur.
    Task<Olay> AcilButonAsync(int yasliId, string? aciklama = null, KonumBilgisi? konum = null);
    // Görüldü / çözüldü: yalnızca yaşlıya atanmış bakıcı (değilse UnauthorizedAccessException).
    Task GorulduIsaretleAsync(int olayId, int bakiciId);
    Task CozulduIsaretleAsync(int olayId, int bakiciId);
    // Toplu kapatma: ya hepsi ya hiçbiri. Bir olay bile bakıcıya ait değilse hiçbiri kapatılmaz.
    // Zaten çözülmüş olanlar atlanır. Döndürdüğü değer bu işlemle kapatılan olay sayısıdır.
    Task<int> TopluCozAsync(IReadOnlyCollection<int> olayIdler, int bakiciId);
    Task SilAsync(int id);
}
