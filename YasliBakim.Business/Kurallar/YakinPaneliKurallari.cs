using System.ComponentModel.DataAnnotations;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Kurallar;

/// <summary>Yakın panelindeki yaşlı kartının tek bakışta durumu (Hafta 11).</summary>
public enum KartDurumu
{
    [Display(Name = "İyi")] Iyi = 1,
    [Display(Name = "İzlenmeli")] Izlenmeli = 2,
    [Display(Name = "Dikkat")] Dikkat = 3,
    [Display(Name = "Acil")] Acil = 4
}

/// <summary>
/// Yakın paneli iş kuralları (Hafta 11). Kart durumu en kötü sinyalden belirlenir; sıralama da buna göre yapılır,
/// böylece ilgilenilmesi gereken yaşlı listenin başında görünür.
/// </summary>
public static class YakinPaneliKurallari
{
    // Panel bu aralıkla kendiliğinden yenilenir (yakın sayfayı açık bırakıp başka işe dönebilir).
    public const int YenilemeSaniye = 60;

    public static KartDurumu GenelDurum(AcikOlayOzeti? olaylar, DateTime? sonYasamBelirtisi, RiskDuzeyi? sonAnaliz, DateTime simdi)
    {
        if (olaylar is { AcilVar: true })
            return KartDurumu.Acil;
        if (olaylar is { EnYuksekSeviye: >= OlaySeviyesi.Yuksek }
            || (sonYasamBelirtisi is { } son && simdi - son >= AnomaliKurallari.SessizlikSuresi)
            || sonAnaliz >= RiskDuzeyi.Orta)
            return KartDurumu.Dikkat;
        if (olaylar is { Sayi: > 0 } || sonYasamBelirtisi is null || sonAnaliz >= RiskDuzeyi.Dusuk)
            return KartDurumu.Izlenmeli;
        return KartDurumu.Iyi;
    }

    /// <summary>"3 saat önce" gibi okunur süre. Kartta mutlak saat de gösterilir; bu yalnızca hızlı okuma için.</summary>
    public static string GecenSure(DateTime zaman, DateTime simdi)
    {
        var fark = simdi - zaman;
        if (fark < TimeSpan.FromMinutes(1)) return "az önce";
        if (fark < TimeSpan.FromHours(1)) return $"{(int)fark.TotalMinutes} dk önce";
        if (fark < TimeSpan.FromDays(1)) return $"{(int)fark.TotalHours} saat önce";
        return $"{(int)fark.TotalDays} gün önce";
    }
}
