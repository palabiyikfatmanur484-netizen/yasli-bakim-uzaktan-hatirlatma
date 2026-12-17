using YasliBakim.Business.Entegrasyon;
using YasliBakim.Entities.Enums;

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

    // Hafta 11 – bildirim yönetimi: bildirim kayıtları oluşturulmamış olaylar için, yakınların tercihine göre "Bekliyor"
    // bildirimler oluşturur (acil buton her yakına). Döndürdüğü değer işlenen olay sayısıdır.
    Task<int> OlayBildirimleriniPlanlaAsync();

    // Hafta 11 – acil durum yükseltmesi: 5 dakikadır kimsenin görmediği acil olaylar için tüm yakınlara tekrar bildirimi (bir kez).
    Task<int> AcilYukseltmeleriIsleAsync();

    // Yakının "bu seviyeden itibaren bildir" tercihi. Geçersiz değer ArgumentException.
    Task<OlaySeviyesi> TercihGetirAsync(int bakiciId);
    Task TercihGuncelleAsync(int bakiciId, OlaySeviyesi enAzSeviye);

    // Hafta 12: saklama süresini (BildirimKurallari.SaklamaSuresi) aşan, işlemi bitmiş bildirimleri siler.
    Task<int> EskiBildirimleriTemizleAsync();
}
