using YasliBakim.Entities.Enums;
using YasliBakim.Entities.Concrete;

namespace YasliBakim.DataAccess.Abstract;

public interface IBildirimRepository : IGenericRepository<Bildirim>
{
    // Gönderim sırası gelmiş bekleyen bildirimler (en eskisi önce), olay + yaşlı + alıcıyla birlikte.
    // Durumları güncelleneceği için izlenen (tracked) nesneler döner.
    Task<List<Bildirim>> GetGonderilecekAsync(DateTime simdi, int enFazla);

    // Hafta 12 – bildirim geçmişi: süzgece uyan bildirimler (en yeni önce) ve toplam sayı; olay, yaşlı ve alıcıyla (salt okunur).
    // yasliIdler verilirse yalnızca bu yaşlıların olaylarına ait bildirimler (bakıcı sahipliği servis katmanında hesaplanır).
    Task<(List<Bildirim> Kayitlar, int Toplam)> GetGecmisAsync(BildirimSorgusu sorgu, IReadOnlyCollection<int>? yasliIdler, int atla, int al);

    // Hafta 12 – saklama süresi: sinirdan eski, artık işlenmeyecek (Bekliyor olmayan) bildirimleri siler; silinen sayıyı döner.
    Task<int> EskileriSilAsync(DateTime sinir);
}

// Bildirim geçmişi süzgeci; boş bırakılan alan uygulanmaz. Tarihler OlusturmaTarihi'ne göre, [Baslangic, Bitis).
public record BildirimSorgusu(int? YasliId = null, BildirimDurumu? Durum = null, DateTime? Baslangic = null, DateTime? Bitis = null);
