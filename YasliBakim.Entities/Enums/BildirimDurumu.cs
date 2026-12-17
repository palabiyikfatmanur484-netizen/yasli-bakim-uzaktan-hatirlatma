using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

public enum BildirimDurumu
{
    [Display(Name = "Bekliyor")] Bekliyor = 1,
    [Display(Name = "Gönderildi")] Gonderildi = 2,
    [Display(Name = "Başarısız")] Basarisiz = 3,
    // Alıcının bildirim kanalı tanımlı değil ya da tercihine göre gönderilmedi.
    [Display(Name = "Gönderilmedi")] Atlandi = 4
}
