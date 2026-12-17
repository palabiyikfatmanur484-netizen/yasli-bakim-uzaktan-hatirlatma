using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

/// <summary>
/// Aktivite analizinin sonucu (Hafta 10). Olay seviyesinden ayrıdır: "Yok" ve "Düşük" olay açmaz, yalnızca panelde görünür.
/// </summary>
public enum RiskDuzeyi
{
    [Display(Name = "Yok")] Yok = 0,
    [Display(Name = "Düşük")] Dusuk = 1,
    [Display(Name = "Orta")] Orta = 2,
    [Display(Name = "Yüksek")] Yuksek = 3
}
