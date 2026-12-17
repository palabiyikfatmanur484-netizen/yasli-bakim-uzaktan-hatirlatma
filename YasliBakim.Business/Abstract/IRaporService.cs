using YasliBakim.Business.Raporlama;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;

namespace YasliBakim.Business.Abstract;

/// <summary>
/// Hafta 12 – bakım raporu ve bildirim geçmişi. bakiciId verilirse (bakıcı) yalnızca ona atanmış yaşlılar;
/// null ise (yönetici) hepsi. Atanmamış yaşlı istenirse UnauthorizedAccessException.
/// </summary>
public interface IRaporService
{
    Task<List<Yasli>> RaporYaslilariAsync(int? bakiciId);

    /// <param name="gun">7, 30 ya da 90 (BakimRaporuKurallari.Donemler); başkası ArgumentException.</param>
    Task<BakimRaporu> BakimRaporuAsync(int yasliId, int gun, int? bakiciId);

    Task<BildirimSayfasi> BildirimGecmisiAsync(BildirimSorgusu sorgu, int sayfa, int? bakiciId);

    /// <summary>CSV için en çok DisaAktarmaSiniri kayıt; Kesildi = daha fazlası vardı.</summary>
    Task<(List<Bildirim> Kayitlar, bool Kesildi)> BildirimleriDisaAktarAsync(BildirimSorgusu sorgu, int? bakiciId);
}

public record BildirimSayfasi(List<Bildirim> Kayitlar, int Toplam, int Sayfa, int SayfaSayisi);
