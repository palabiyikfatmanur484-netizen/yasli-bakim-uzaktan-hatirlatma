using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

public enum OlayDurumu
{
    [Display(Name = "Açık")] Acik = 1,
    [Display(Name = "Görüldü")] Goruldu = 2,
    [Display(Name = "Çözüldü")] Cozuldu = 3
}
