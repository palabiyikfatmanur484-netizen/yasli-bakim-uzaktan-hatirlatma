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

    // Hafta 11 – bildirim yönetimi: yakınlara bildirim kayıtları henüz oluşturulmamış olaylar (eskiden yeniye, izlenen).
    // Yaşlı, atanmış yakınlar ve onların tercihleri birlikte yüklenir.
    Task<List<Olay>> GetBildirimiPlanlanmamisAsync(int enFazla);

    // Hafta 11 – acil durum yükseltmesi: sinir anından önce açılmış, hâlâ "Açık" ve yükseltilmemiş acil olaylar (izlenen).
    Task<List<Olay>> GetYukseltmeAdaylariAsync(DateTime sinir);

    // Hafta 11 – yakın paneli: yaşlı başına çözülmemiş olay sayısı, en yüksek seviye ve açık acil olay olup olmadığı.
    Task<List<AcikOlayOzeti>> GetAcikOlayOzetiAsync(int? bakiciId);
    // Hafta 12 – bakım raporu: yaşlının oluşma zamanı [baslangic, bitis) aralığındaki tüm olayları (salt okunur).
    Task<List<Olay>> GetDonemOlaylariAsync(int yasliId, DateTime baslangic, DateTime bitis);
}

public record AcikOlayOzeti(int YasliId, int Sayi, OlaySeviyesi EnYuksekSeviye, bool AcilVar);
