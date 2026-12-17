using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Raporlama;

// Hafta 12 – dönemsel bakım raporu. Tüm değerler BakimRaporuKurallari.Hesapla ile, ham kayıtlardan üretilir;
// veritabanında ayrı bir "rapor" tablosu yoktur (rapor her açılışta güncel veriden hesaplanır).

/// <summary>Bir günün değerleri. Null = o gün için veri yok (grafikte boşluk, sıfır değil).</summary>
public record GunlukDeger(
    DateOnly Gun,
    bool KayitVar,            // yaşlıdan o gün en az bir yaşam belirtisi geldi mi
    int PlanlananDoz,
    int AlinanDoz,
    double? IlacUyumuYuzde,   // o gün planlanmış ilaç dozu yoksa null
    double? RuhHali,          // 1 (çok iyi) – 5 (çok kötü); günlük durum yoksa null
    int? Agri,                // 0 – 10; girilmemişse null
    int? AktiviteDakika);     // kayıt olan günde aktivite yoksa 0; hiç kayıt yoksa null (bilinmiyor)

/// <summary>Bir dönemin özet ölçütleri.</summary>
public record DonemOlcutleri(
    int ToplamGun,
    int KayitliGun,
    int PlanlananDoz,
    int ZamanindaDoz,
    int GecDoz,
    int AtlananDoz,
    int KacirilanDoz,
    double? IlacUyumuYuzde,       // (zamanında + geç) / planlanan; planlanan doz yoksa null
    int PlanlananHatirlatma,      // ilaç dahil tüm hatırlatma türleri
    double? HatirlatmaUyumuYuzde,
    int DurumBildirimi,
    double? OrtRuhHali,
    double? OrtAgri,
    int? EnYuksekAgri,
    int AktiviteDakika,
    int AktiviteSayisi,
    double? GunlukAktiviteDakika) // yalnızca kayıtlı günlere bölünür; kayıtlı gün yoksa null
{
    public int AlinanDoz => ZamanindaDoz + GecDoz;
    public double KapsamYuzde => ToplamGun == 0 ? 0 : Math.Round(100.0 * KayitliGun / ToplamGun, 1);
}

public record TurSayisi(OlayTuru Tur, int Sayi);
public record SeviyeSayisi(OlaySeviyesi Seviye, int Sayi);
public record KategoriToplami(AktiviteKategorisi? Kategori, int Dakika, int Sayi);

/// <summary>Dönemdeki olayların özeti; tepki süresi = ilk "Gördüm"/"Çözüldü" − oluşma.</summary>
public record OlayOlcutleri(
    int Toplam,
    int Acil,
    int Cozulmemis,
    int Yukseltilen,
    IReadOnlyList<TurSayisi> TureGore,
    IReadOnlyList<SeviyeSayisi> SeviyeyeGore,
    double? OrtancaTepkiDakika,
    int TepkisiOlculen,           // görülme zamanı kayıtlı olay sayısı (ortanca bunlardan)
    double? OrtancaCozulmeDakika,
    int Cozulen);

public record BakimRaporu(
    int YasliId,
    string AdSoyad,
    int Gun,
    DateTime Baslangic,           // dahil
    DateTime Bitis,               // hariç
    DateTime OlusturmaZamani,
    DonemOlcutleri Bu,
    DonemOlcutleri Onceki,        // aynı uzunluktaki bir önceki dönem
    OlayOlcutleri Olaylar,
    int OncekiOlaySayisi,
    IReadOnlyList<GunlukDeger> Gunluk,
    IReadOnlyList<KategoriToplami> Kategoriler,
    IReadOnlyList<string> VeriUyarilari);
