using YasliBakim.Business.Entegrasyon;

namespace YasliBakim.Business.Abstract;

/// <summary>
/// Yakınlara harici bildirim (Hafta 9). Olay açılırken bildirimler "Bekliyor" olarak yazılır (OlayManager);
/// bu servis onları harici kanala gönderir, sonucu kaydeder ve geçici hatada yeniden dener.
/// </summary>
public interface IBildirimService
{
    // Zamanı gelmiş bekleyen bildirimleri gönderir; döndürdüğü değer bu turda işlenen (gönderilen/atlanan/başarısız) sayısıdır.
    Task<int> BekleyenleriGonderAsync(CancellationToken iptal = default);

    // Bakıcının bildirim konusu (ntfy topic). Boş bırakılırsa harici bildirim kapanır.
    Task<string?> KonuGetirAsync(int bakiciId);
    Task KonuGuncelleAsync(int bakiciId, string? konu);

    // Ayarlar sayfasındaki "Test bildirimi gönder": kayıt açmadan doğrudan kanala gönderir, sonucu döndürür.
    Task<GonderimSonucu> TestGonderAsync(int bakiciId, CancellationToken iptal = default);
}
