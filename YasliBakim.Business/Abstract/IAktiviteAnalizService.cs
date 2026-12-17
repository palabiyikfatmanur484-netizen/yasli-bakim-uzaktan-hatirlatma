using YasliBakim.Entities.Concrete;

namespace YasliBakim.Business.Abstract;

/// <summary>Panel satırı: yaşlı ve (varsa) en son analizi.</summary>
public record AnalizSatiri(Yasli Yasli, AktiviteAnalizi? SonAnaliz);

/// <summary>
/// Aktivite anomali tespiti (Hafta 10, yapay zekâ bileşeni): son 7 gün önceki 7 günle karşılaştırılır.
/// Kural her zaman çalışır; model etkinse ve veri yeterliyse modelin doğrulanmış kararı kuralla birleştirilir.
/// </summary>
public interface IAktiviteAnalizService
{
    // bakiciId verilirse yaşlı o bakıcıya atanmış olmalı (yoksa UnauthorizedAccessException). Yaşlı yoksa KeyNotFoundException.
    Task<AktiviteAnalizi> AnalizEtAsync(int yasliId, int? bakiciId = null, CancellationToken iptal = default);

    // Son 24 saatte analiz edilmemiş yaşlıları (en eskiden başlayarak, en çok 20) analiz eder. Analiz sayısını döner.
    Task<int> OtomatikAnalizEtAsync(CancellationToken iptal = default);

    // bakiciId verilirse yalnızca o bakıcının yaşlıları; verilmezse (yönetici) hepsi.
    Task<List<AnalizSatiri>> SonAnalizlerAsync(int? bakiciId);
}
