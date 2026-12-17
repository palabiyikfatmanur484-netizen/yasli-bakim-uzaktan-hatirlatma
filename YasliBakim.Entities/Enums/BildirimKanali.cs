using System.ComponentModel.DataAnnotations;

namespace YasliBakim.Entities.Enums;

// Bildirimin gönderildiği harici servis. Yeni kanal (SMS, e-posta) eklenirse buraya değer eklenir.
public enum BildirimKanali
{
    [Display(Name = "ntfy (anlık bildirim)")] Ntfy = 1
}
