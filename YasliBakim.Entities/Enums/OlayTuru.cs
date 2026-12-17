using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

public enum OlayTuru
{
    [Display(Name = "Acil buton")] AcilButon = 1,
    [Display(Name = "Kaçırılan hatırlatma")] KacirilanHatirlatma = 2,
    [Display(Name = "Anomali")] Anomali = 3,
    // Hafta 10: uzun süre yaşlıdan hiçbir kayıt gelmedi. Sütun int, CHECK yok: yeni değer migration gerektirmez.
    [Display(Name = "Uzun sessizlik")] Sessizlik = 4,
    // Hafta 10 – yapay zekâ bileşeni: son 7 günün örüntüsü önceki 7 günden belirgin biçimde farklı (AktiviteAnalizi).
    [Display(Name = "Aktivite örüntüsü değişti")] AktiviteOruntusu = 5
}
