using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

public enum OlayTuru
{
    [Display(Name = "Acil buton")] AcilButon = 1,
    [Display(Name = "Kaçırılan hatırlatma")] KacirilanHatirlatma = 2,
    [Display(Name = "Anomali")] Anomali = 3
}
