using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.DataAccess.Abstract;

public interface IOlayRepository : IGenericRepository<Olay>
{
    // Çözülmemiş olaylar: önce en yüksek seviye, sonra en yeni.
    // bakiciId verilirse yalnızca o bakıcıya atanmış yaşlıların olayları döner.
    // Filtreler (Hafta 10): yaşlı, tür ve en az seviye; boş bırakılan filtre uygulanmaz.
    Task<List<Olay>> GetAcikOlaylarAsync(int? bakiciId = null, int? yasliId = null, OlayTuru? tur = null, OlaySeviyesi? enAzSeviye = null);

    // Verilen türdeki olayların yaşlı başına en yeni oluşma zamanı (çözülmüşler dahil).
    Task<Dictionary<int, DateTime>> GetSonOlayZamanlariAsync(OlayTuru tur);
}
