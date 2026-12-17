using YasliBakim.Business.Raporlama;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Kurallar;

/// <summary>
/// Hafta 12 – bakım raporunun hesaplama kuralları. Saf fonksiyonlar: veritabanı olmadan test edilir.
/// Eksik veri ilkesi: veri olmayan gün "0" değil "bilinmiyor" (null) sayılır; ortalamalar yalnızca verisi olan
/// günlerden alınır ve raporda ne kadar verinin eksik olduğu açıkça yazılır.
/// </summary>
public static class BakimRaporuKurallari
{
    public static readonly IReadOnlyList<int> Donemler = [7, 30, 90];
    public const int VarsayilanDonem = 30;

    public static bool DonemGecerliMi(int gun) => Donemler.Contains(gun);

    /// <summary>Son <paramref name="gun"/> gün, bugün dahil: [bugün − (gun−1), yarın 00:00).</summary>
    public static (DateTime Baslangic, DateTime Bitis) DonemAraligi(int gun, DateTime simdi)
    {
        if (!DonemGecerliMi(gun))
            throw new ArgumentException($"Rapor dönemi {string.Join(", ", Donemler)} günden biri olmalı.");
        var bitis = simdi.Date.AddDays(1);
        return (bitis.AddDays(-gun), bitis);
    }

    /// <summary>
    /// kayitlar: KayitZamani [önceki dönem başı, bitis) aralığındaki tüm kayıtlar;
    /// onaylar: PlanlananZaman aynı aralıktaki hatırlatma onayları (Hatirlatma yüklü);
    /// olaylar: OlusmaZamani bu dönemdeki olaylar.
    /// </summary>
    public static BakimRaporu Hesapla(int yasliId, string adSoyad, int gun, DateTime simdi,
        IEnumerable<AktiviteKaydi> kayitlar, IEnumerable<AktiviteKaydi> onaylar, IEnumerable<Olay> olaylar, int oncekiOlaySayisi)
    {
        var (bas, bit) = DonemAraligi(gun, simdi);
        var oncekiBas = bas.AddDays(-gun);
        var kayitListesi = kayitlar.ToList();
        var onayListesi = onaylar.ToList();
        var olayListesi = olaylar.ToList();

        var gunluk = GunlukSeri(kayitListesi, onayListesi, bas, gun);
        var bu = Ozetle(gunluk, kayitListesi, onayListesi, bas, bit);
        var onceki = Ozetle(GunlukSeri(kayitListesi, onayListesi, oncekiBas, gun), kayitListesi, onayListesi, oncekiBas, bas);
        var olayOlcutleri = OlaylariOzetle(olayListesi);

        var kategoriler = kayitListesi
            .Where(k => k.Tur == AktiviteTuru.Aktivite && k.KayitZamani >= bas && k.KayitZamani < bit)
            .GroupBy(k => k.Kategori)
            .Select(g => new KategoriToplami(g.Key, g.Sum(k => k.SureDakika ?? 0), g.Count()))
            .OrderByDescending(k => k.Dakika).ThenBy(k => k.Kategori)
            .ToList();

        return new BakimRaporu(yasliId, adSoyad, gun, bas, bit, simdi, bu, onceki, olayOlcutleri, oncekiOlaySayisi,
            gunluk, kategoriler, Uyarilar(bu, onceki, olayListesi, bit, simdi));
    }

    public static List<GunlukDeger> GunlukSeri(List<AktiviteKaydi> kayitlar, List<AktiviteKaydi> onaylar, DateTime bas, int gun)
    {
        var gunKayitlari = kayitlar.ToLookup(k => DateOnly.FromDateTime(k.KayitZamani));
        var gunDozlari = onaylar.Where(IlacDozuMu).ToLookup(o => DateOnly.FromDateTime(o.PlanlananZaman!.Value));
        var seri = new List<GunlukDeger>(gun);
        for (var i = 0; i < gun; i++)
        {
            var g = DateOnly.FromDateTime(bas.AddDays(i));
            var kayit = gunKayitlari[g].ToList();
            var kayitVar = kayit.Any(AnomaliKurallari.YasamBelirtisiMi);
            var dozlar = gunDozlari[g].ToList();
            var alinan = dozlar.Count(AlindiMi);
            // Günde birden fazla durum girilmişse (güncellenmişse) en sonuncusu geçerlidir.
            var durum = kayit.Where(k => k.Tur == AktiviteTuru.GunlukDurum).MaxBy(k => k.KayitZamani);
            seri.Add(new GunlukDeger(
                Gun: g,
                KayitVar: kayitVar,
                PlanlananDoz: dozlar.Count,
                AlinanDoz: alinan,
                IlacUyumuYuzde: Yuzde(alinan, dozlar.Count),
                RuhHali: durum?.RuhHali is { } r ? (int)r : null,
                Agri: durum?.AgriSeviyesi,
                AktiviteDakika: kayitVar ? kayit.Where(k => k.Tur == AktiviteTuru.Aktivite).Sum(k => k.SureDakika ?? 0) : null));
        }
        return seri;
    }

    private static DonemOlcutleri Ozetle(List<GunlukDeger> gunluk, List<AktiviteKaydi> kayitlar, List<AktiviteKaydi> onaylar,
        DateTime bas, DateTime bit)
    {
        var donemOnaylari = onaylar.Where(o => o.PlanlananZaman >= bas && o.PlanlananZaman < bit).ToList();
        var dozlar = donemOnaylari.Where(IlacDozuMu).ToList();
        var zamaninda = dozlar.Count(d => d.Durum == AktiviteDurumu.Tamamlandi);
        var gec = dozlar.Count(d => d.Durum == AktiviteDurumu.Gecikti);
        var aktiviteler = kayitlar.Where(k => k.Tur == AktiviteTuru.Aktivite && k.KayitZamani >= bas && k.KayitZamani < bit).ToList();
        var kayitliGun = gunluk.Count(g => g.KayitVar);
        var aktiviteDakika = aktiviteler.Sum(a => a.SureDakika ?? 0);
        var ruhHalleri = gunluk.Where(g => g.RuhHali is not null).Select(g => g.RuhHali!.Value).ToList();
        var agrilar = gunluk.Where(g => g.Agri is not null).Select(g => g.Agri!.Value).ToList();

        return new DonemOlcutleri(
            ToplamGun: gunluk.Count,
            KayitliGun: kayitliGun,
            PlanlananDoz: dozlar.Count,
            ZamanindaDoz: zamaninda,
            GecDoz: gec,
            AtlananDoz: dozlar.Count(d => d.Durum == AktiviteDurumu.Atlandi),
            KacirilanDoz: dozlar.Count(d => d.Durum == AktiviteDurumu.Kacirildi),
            IlacUyumuYuzde: Yuzde(zamaninda + gec, dozlar.Count),
            PlanlananHatirlatma: donemOnaylari.Count,
            HatirlatmaUyumuYuzde: Yuzde(donemOnaylari.Count(AlindiMi), donemOnaylari.Count),
            DurumBildirimi: kayitlar.Where(k => k.Tur == AktiviteTuru.GunlukDurum && k.KayitZamani >= bas && k.KayitZamani < bit)
                .Select(k => DateOnly.FromDateTime(k.KayitZamani)).Distinct().Count(),   // durum bildirilen gün sayısı
            OrtRuhHali: ruhHalleri.Count == 0 ? null : Math.Round(ruhHalleri.Average(), 2),
            OrtAgri: agrilar.Count == 0 ? null : Math.Round(agrilar.Average(), 2),
            EnYuksekAgri: agrilar.Count == 0 ? null : agrilar.Max(),
            AktiviteDakika: aktiviteDakika,
            AktiviteSayisi: aktiviteler.Count,
            GunlukAktiviteDakika: kayitliGun == 0 ? null : Math.Round((double)aktiviteDakika / kayitliGun, 1));
    }

    public static OlayOlcutleri OlaylariOzetle(IReadOnlyCollection<Olay> olaylar)
    {
        var tepkiler = olaylar.Where(o => o.GorulmeZamani is not null)
            .Select(o => (o.GorulmeZamani!.Value - o.OlusmaZamani).TotalMinutes).ToList();
        var cozulmeler = olaylar.Where(o => o.Durum == OlayDurumu.Cozuldu && o.CozulmeZamani is not null)
            .Select(o => (o.CozulmeZamani!.Value - o.OlusmaZamani).TotalMinutes).ToList();

        return new OlayOlcutleri(
            Toplam: olaylar.Count,
            Acil: olaylar.Count(o => o.Tur == OlayTuru.AcilButon),
            Cozulmemis: olaylar.Count(o => o.Durum != OlayDurumu.Cozuldu),
            Yukseltilen: olaylar.Count(o => o.YukseltmeZamani is not null),
            TureGore: olaylar.GroupBy(o => o.Tur).Select(g => new TurSayisi(g.Key, g.Count()))
                .OrderByDescending(t => t.Sayi).ThenBy(t => t.Tur).ToList(),
            SeviyeyeGore: olaylar.GroupBy(o => o.Seviye).Select(g => new SeviyeSayisi(g.Key, g.Count()))
                .OrderByDescending(s => s.Seviye).ToList(),
            OrtancaTepkiDakika: Ortanca(tepkiler),
            TepkisiOlculen: tepkiler.Count,
            OrtancaCozulmeDakika: Ortanca(cozulmeler),
            Cozulen: cozulmeler.Count);
    }

    private static List<string> Uyarilar(DonemOlcutleri bu, DonemOlcutleri onceki, List<Olay> olaylar, DateTime bit, DateTime simdi)
    {
        var u = new List<string>();
        if (bu.KayitliGun == 0)
            u.Add("Bu dönemde yaşlıdan hiç kayıt gelmedi; ortalamalar hesaplanamadı.");
        else if (bu.KayitliGun < bu.ToplamGun)
            u.Add($"{bu.ToplamGun} günün {bu.ToplamGun - bu.KayitliGun} gününde yaşlıdan hiç kayıt yok. Ortalamalar yalnızca kayıtlı " +
                  "günlerden hesaplandı; grafiklerde bu günler boş bırakıldı (sıfır olarak çizilmedi).");
        if (bu.PlanlananDoz == 0)
            u.Add("Dönemde planlanmış ilaç dozu kaydı yok; ilaç uyumu hesaplanamadı.");
        if (onceki.KayitliGun == 0)
            u.Add("Önceki dönemde veri yok; önceki döneme göre değişim gösterilmedi.");
        var tepkisiz = olaylar.Count(o => o.GorulmeZamani is null && o.Durum != OlayDurumu.Acik);
        if (tepkisiz > 0)
            u.Add($"{tepkisiz} olayın ilk tepki zamanı kayıtlı değil (bu özellikten önce kapatılmış); tepki süresine katılmadı.");
        var acik = olaylar.Count(o => o.Durum == OlayDurumu.Acik);
        if (acik > 0)
            u.Add($"{acik} olay henüz görülmedi; bunlar tepki süresine katılmadı (ortanca bu yüzden olduğundan kısa görünebilir).");
        if (bit > simdi)
            u.Add("Dönem bugünü de kapsıyor; bugünün değerleri gün bitince değişebilir.");
        return u;
    }

    /// <summary>Bu dönem − önceki dönem; ikisinden biri yoksa null (karşılaştırılamaz).</summary>
    public static double? Fark(double? bu, double? onceki) => bu is { } b && onceki is { } o ? Math.Round(b - o, 1) : null;

    public static double? Ortanca(IReadOnlyCollection<double> degerler)
    {
        if (degerler.Count == 0) return null;
        var s = degerler.Order().ToList();
        var orta = s.Count / 2;
        return Math.Round(s.Count % 2 == 1 ? s[orta] : (s[orta - 1] + s[orta]) / 2, 1);
    }

    /// <summary>"35 dk", "2 sa 10 dk", "1 gün 3 sa".</summary>
    public static string SureMetni(double? dakika)
    {
        if (dakika is not { } d) return "—";
        var t = TimeSpan.FromMinutes(Math.Round(d));
        if (t.TotalMinutes < 60) return $"{(int)t.TotalMinutes} dk";
        if (t.TotalHours < 24) return t.Minutes == 0 ? $"{(int)t.TotalHours} sa" : $"{(int)t.TotalHours} sa {t.Minutes} dk";
        return t.Hours == 0 ? $"{t.Days} gün" : $"{t.Days} gün {t.Hours} sa";
    }

    private static bool IlacDozuMu(AktiviteKaydi o) => o.PlanlananZaman is not null && o.Hatirlatma?.Tur == HatirlatmaTuru.Ilac;

    private static bool AlindiMi(AktiviteKaydi o) => o.Durum is AktiviteDurumu.Tamamlandi or AktiviteDurumu.Gecikti;

    private static double? Yuzde(int pay, int payda) => payda == 0 ? null : Math.Round(100.0 * pay / payda, 1);
}
