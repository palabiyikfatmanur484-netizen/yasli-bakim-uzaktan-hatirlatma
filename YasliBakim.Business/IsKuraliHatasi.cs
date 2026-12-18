namespace YasliBakim.Business;

/// <summary>
/// Kullanıcıya gösterilebilecek iş kuralı ihlali: geçersiz girdi ("Süre 1 ile 480 dakika arasında olmalı")
/// ya da duruma aykırı işlem ("Bu olay zaten çözüldü"). Mesajı her zaman Türkçe ve teknik ayrıntı içermez.
/// </summary>
/// <remarks>
/// Sunum katmanı yalnızca bu tipi yakalayıp mesajını gösterir. .NET'in kendi <see cref="ArgumentException"/> /
/// <see cref="InvalidOperationException"/> hataları (programlama hatası, taşma, çerçeve hatası) yakalanmaz;
/// hata sayfasına düşer ve günlüğe yazılır. Böylece bir hata "doğrulama mesajı" kılığında gizlenemez
/// (Hafta 13, hata #17).
/// </remarks>
public sealed class IsKuraliHatasi(string mesaj) : Exception(mesaj);
