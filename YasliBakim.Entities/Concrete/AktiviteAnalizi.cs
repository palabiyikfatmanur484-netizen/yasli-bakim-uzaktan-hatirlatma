using YasliBakim.Entities.Enums;

namespace YasliBakim.Entities.Concrete;

/// <summary>
/// Bir yaşlının son 7 gününün önceki 7 günle karşılaştırılması (Hafta 10, yapay zekâ bileşeni).
/// Her analiz saklanır: hangi veriye bakıldığı, kuralın ve yapay zekânın ne dediği ve son kararın nereden geldiği izlenebilir.
/// </summary>
public class AktiviteAnalizi : BaseEntity
{
    public int YasliId { get; set; }
    public Yasli Yasli { get; set; } = null!;

    public DateTime AnalizZamani { get; set; }
    public DateTime DonemBaslangic { get; set; }   // önceki dönemin başı (14 gün önce)
    public DateTime DonemBitis { get; set; }       // analiz anı

    public RiskDuzeyi KuralDuzeyi { get; set; }
    public RiskDuzeyi? YapayZekaDuzeyi { get; set; }   // yanıt geçerliyse
    public RiskDuzeyi SonucDuzeyi { get; set; }
    public AnalizKaynagi Kaynak { get; set; }

    // Satır başına bir gerekçe (kuraldan ya da doğrulanmış yapay zekâ yanıtından).
    public string? Gerekceler { get; set; }
    public string? Oneri { get; set; }

    // Modele gönderilen anonim özet (JSON). Ad, telefon, not gibi kişisel alan içermez.
    public string OzetJson { get; set; } = null!;
    // Modelin ham yanıtı (kısaltılmış) ve kullanılamadıysa nedeni: istem/çıktı belgelemesi ve hata ayıklama için.
    public string? YapayZekaYaniti { get; set; }
    public string? Hata { get; set; }
    public string? Model { get; set; }

    // Sonuç Orta veya Yüksek ise açılan olay.
    public int? OlayId { get; set; }
    public Olay? Olay { get; set; }
}
