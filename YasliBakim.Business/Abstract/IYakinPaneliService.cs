using YasliBakim.Business.Kurallar;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Abstract;

/// <summary>Yakın panelinde bir yaşlının özet kartı.</summary>
public record YasliDurumKarti(Yasli Yasli, KartDurumu Durum, int AcikOlay, OlaySeviyesi? EnYuksekSeviye, bool AcilVar,
    DateTime? SonYasamBelirtisi, RiskDuzeyi? SonAnaliz);

/// <summary>Menüdeki rozet: çözülmemiş olay sayısı ve aralarında acil olup olmadığı.</summary>
public record OlayRozeti(int Sayi, bool AcilVar);

/// <summary>
/// Yakın paneli (Hafta 11). bakiciId verilirse yalnızca o bakıcıya atanmış yaşlılar; verilmezse (yönetici) hepsi.
/// Erişim denetimi sorguda yapılır: bakıcının göremeyeceği yaşlının verisi hiç okunmaz.
/// </summary>
public interface IYakinPaneliService
{
    Task<List<YasliDurumKarti>> KartlariGetirAsync(int? bakiciId);
    Task<OlayRozeti> RozetGetirAsync(int? bakiciId);
}
