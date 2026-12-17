using System.Text.Json.Serialization;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.YapayZeka;

/// <summary>
/// Bir dönemin (7 gün) sayısal özeti. Modele yalnızca bu sayılar gider: ad, telefon, adres, not, hastalık bilgisi gitmez.
/// JSON adları istemde ve doğrulamada aynen kullanılır (ör. gerekçenin "alan"ı bu adlardan birine dayanmalı).
/// </summary>
public record DonemOzeti(
    [property: JsonPropertyName("kayitli_gun")] int KayitliGun,            // en az bir kaydın olduğu gün sayısı (0–7)
    [property: JsonPropertyName("planlanan_doz")] int PlanlananDoz,        // ilaç hatırlatmalarının onay kaydı sayısı
    [property: JsonPropertyName("alinan_doz")] int AlinanDoz,              // zamanında ya da geç alındı
    [property: JsonPropertyName("atlanan_doz")] int AtlananDoz,
    [property: JsonPropertyName("kacirilan_doz")] int KacirilanDoz,
    [property: JsonPropertyName("ilac_uyumu_yuzde")] double? IlacUyumuYuzde,   // doz yoksa null
    [property: JsonPropertyName("durum_bildirimi")] int DurumBildirimi,
    [property: JsonPropertyName("ort_ruh_hali")] double? OrtRuhHali,       // 1 çok iyi … 5 çok kötü; bildirim yoksa null
    [property: JsonPropertyName("ort_agri")] double? OrtAgri,              // 0–10; bildirim yoksa null
    [property: JsonPropertyName("en_yuksek_agri")] int? EnYuksekAgri,
    [property: JsonPropertyName("aktivite_dakika")] int AktiviteDakika,
    [property: JsonPropertyName("aktivite_sayisi")] int AktiviteSayisi);

public record AktiviteOzeti(
    [property: JsonPropertyName("son_7_gun")] DonemOzeti Son,
    [property: JsonPropertyName("onceki_7_gun")] DonemOzeti Onceki);

/// <summary>Kural tabanlı analizin bulduğu tek bir sinyal. Alan, gerekçe alanlarıyla aynı sözlükten gelir.</summary>
public record KuralSinyali(string Alan, RiskDuzeyi Duzey, string Aciklama);

public record KuralSonucu(RiskDuzeyi Duzey, IReadOnlyList<KuralSinyali> Sinyaller, bool VeriYeterli);

/// <summary>Doğrulamadan geçmiş yapay zekâ kararı.</summary>
public record YapayZekaKarari(bool AnomaliVar, RiskDuzeyi Duzey, IReadOnlyList<YapayZekaGerekcesi> Gerekceler, string? Oneri);

public record YapayZekaGerekcesi(string Alan, string Aciklama);

public record DogrulamaSonucu(bool Gecerli, YapayZekaKarari? Karar, string? Hata)
{
    public static DogrulamaSonucu Tamam(YapayZekaKarari karar) => new(true, karar, null);
    public static DogrulamaSonucu Gecersiz(string hata) => new(false, null, hata);
}
