using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

/// <summary>
/// Analiz sonucunun nereden geldiği (Hafta 10). Panelde gösterilir: bakıcı kararın yapay zekâdan mı kuraldan mı geldiğini bilir.
/// </summary>
public enum AnalizKaynagi
{
    // Yapay zekâ kapalı (anahtar yok) ya da veri yetersiz olduğu için çağrılmadı.
    [Display(Name = "Kural")] Kural = 1,
    // Yapay zekâ yanıtı doğrulamadan geçti ve kural sonucuyla birleştirildi.
    [Display(Name = "Yapay zekâ + kural")] YapayZeka = 2,
    // Yapay zekâ çağrıldı ama yanıt alınamadı ya da doğrulamadan geçmedi; kural sonucu kullanıldı.
    [Display(Name = "Kural (yapay zekâ yanıtı kullanılamadı)")] YedekKural = 3
}
