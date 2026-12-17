using YasliBakim.Entities.Enums;

namespace YasliBakim.Entities.Concrete;

/// <summary>
/// Bir olayın bir yakına harici servis üzerinden gönderilmesi (Hafta 9). "Giden kutusu" (outbox) kaydıdır:
/// olayla aynı transaction'da "Bekliyor" olarak yazılır, arka plan servisi gönderir; başarısız olursa yeniden dener.
/// Böylece harici servis çökse ya da yavaşlasa bile olay kaybolmaz ve acil buton isteği beklemez.
/// </summary>
public class Bildirim : BaseEntity
{
    public int OlayId { get; set; }
    public Olay Olay { get; set; } = null!;

    // Alıcı yakın. Bakıcı silinirse geçmiş korunur, alan NULL olur.
    public int? BakiciId { get; set; }
    public Bakici? Bakici { get; set; }

    public BildirimKanali Kanal { get; set; } = BildirimKanali.Ntfy;
    public BildirimDurumu Durum { get; set; } = BildirimDurumu.Bekliyor;

    public int DenemeSayisi { get; set; }
    // Bekleyen bildirim bu zamandan sonra (yeniden) denenir.
    public DateTime SonrakiDenemeZamani { get; set; }
    public DateTime? GonderimZamani { get; set; }

    // Harici servisin döndürdüğü mesaj kimliği (ntfy "id"): gönderimin kanıtı.
    public string? HariciId { get; set; }
    // Son hatanın kısa açıklaması (zaman aşımı, 403 vb.).
    public string? Hata { get; set; }

    // Hafta 11: acil olay süresinde görülmediği için gönderilen tekrar (yükseltme) bildirimi.
    public bool YukseltmeMi { get; set; }
}
