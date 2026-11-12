using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

public enum OlaySeviyesi
{
    [Display(Name = "Düşük")] Dusuk = 1,
    [Display(Name = "Orta")] Orta = 2,
    [Display(Name = "Yüksek")] Yuksek = 3,
    [Display(Name = "Kritik")] Kritik = 4
}
