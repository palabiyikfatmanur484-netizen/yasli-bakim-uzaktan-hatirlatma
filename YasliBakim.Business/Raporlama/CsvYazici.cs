using System.Globalization;
using System.Text;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Raporlama;

/// <summary>
/// Hafta 12 – dışa aktarma. Türkçe Excel'in doğrudan açabileceği CSV: ayraç ';' (Türkçe bölgede ondalık ayırıcı virgül
/// olduğu için), UTF-8 + BOM (ğ, ş, İ bozulmasın), sayılar tr-TR biçiminde.
/// Güvenlik: '=', '+', '-', '@' ile başlayan hücre Excel'de formül olarak çalışabilir (CSV/formül enjeksiyonu; ör. olay
/// açıklamasına "=HYPERLINK(...)" yazılması). Bu hücrelerin başına ' eklenir, değer metin olarak açılır.
/// </summary>
public static class CsvYazici
{
    public const char Ayrac = ';';
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string Hucre(string? deger)
    {
        if (string.IsNullOrEmpty(deger)) return "";
        if (deger[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            deger = "'" + deger;
        return deger.IndexOfAny([Ayrac, '"', '\n', '\r']) >= 0
            ? "\"" + deger.Replace("\"", "\"\"") + "\""
            : deger;
    }

    public static string Sayi(double? deger) => deger?.ToString("0.##", Tr) ?? "";
    public static string Sayi(int? deger) => deger?.ToString(Tr) ?? "";

    private static void Satir(StringBuilder sb, params string?[] hucreler) =>
        sb.Append(string.Join(Ayrac, hucreler.Select(Hucre))).Append("\r\n");

    // Sayılar Sayi() ile önceden biçimlendirilir; negatif sayı ("-2") formül korumasına takılmasın diye ayrı yazılır.
    private static void SayiSatiri(StringBuilder sb, string ad, string? bu, string? onceki) =>
        sb.Append(Hucre(ad)).Append(Ayrac).Append(bu).Append(Ayrac).Append(onceki).Append("\r\n");

    public static byte[] Kodla(string metin) => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(metin)];

    public static string RaporCsv(BakimRaporu r)
    {
        var sb = new StringBuilder();
        Satir(sb, "Bakım raporu", r.AdSoyad);
        Satir(sb, "Dönem", $"{r.Baslangic:dd.MM.yyyy} – {r.Bitis.AddDays(-1):dd.MM.yyyy} ({r.Gun} gün)");
        Satir(sb, "Oluşturulma", r.OlusturmaZamani.ToString("dd.MM.yyyy HH:mm", Tr));
        sb.Append("\r\n");
        Satir(sb, "Ölçü", "Bu dönem", "Önceki dönem");
        SayiSatiri(sb, "Kayıtlı gün", Sayi(r.Bu.KayitliGun), Sayi(r.Onceki.KayitliGun));
        SayiSatiri(sb, "İlaç uyumu (%)", Sayi(r.Bu.IlacUyumuYuzde), Sayi(r.Onceki.IlacUyumuYuzde));
        SayiSatiri(sb, "Planlanan doz", Sayi(r.Bu.PlanlananDoz), Sayi(r.Onceki.PlanlananDoz));
        SayiSatiri(sb, "Alınan doz", Sayi(r.Bu.AlinanDoz), Sayi(r.Onceki.AlinanDoz));
        SayiSatiri(sb, "Kaçırılan doz", Sayi(r.Bu.KacirilanDoz), Sayi(r.Onceki.KacirilanDoz));
        SayiSatiri(sb, "Ortalama ruh hali (1 çok iyi – 5 çok kötü)", Sayi(r.Bu.OrtRuhHali), Sayi(r.Onceki.OrtRuhHali));
        SayiSatiri(sb, "Ortalama ağrı (0–10)", Sayi(r.Bu.OrtAgri), Sayi(r.Onceki.OrtAgri));
        SayiSatiri(sb, "Toplam aktivite (dk)", Sayi(r.Bu.AktiviteDakika), Sayi(r.Onceki.AktiviteDakika));
        SayiSatiri(sb, "Günlük aktivite (dk, kayıtlı günler)", Sayi(r.Bu.GunlukAktiviteDakika), Sayi(r.Onceki.GunlukAktiviteDakika));
        SayiSatiri(sb, "Olay sayısı", Sayi(r.Olaylar.Toplam), Sayi(r.OncekiOlaySayisi));
        SayiSatiri(sb, "Ortanca tepki süresi (dk)", Sayi(r.Olaylar.OrtancaTepkiDakika), "");
        sb.Append("\r\n");
        Satir(sb, "Gün", "Kayıt var", "Planlanan doz", "Alınan doz", "İlaç uyumu (%)", "Ruh hali", "Ağrı", "Aktivite (dk)");
        foreach (var g in r.Gunluk)
            sb.Append(string.Join(Ayrac, g.Gun.ToString("dd.MM.yyyy", Tr), g.KayitVar ? "Evet" : "Hayır", Sayi(g.PlanlananDoz),
                Sayi(g.AlinanDoz), Sayi(g.IlacUyumuYuzde), Sayi(g.RuhHali), Sayi(g.Agri), Sayi(g.AktiviteDakika))).Append("\r\n");
        if (r.VeriUyarilari.Count > 0)
        {
            sb.Append("\r\n");
            foreach (var u in r.VeriUyarilari)
                Satir(sb, "Not", u);
        }
        return sb.ToString();
    }

    public static string BildirimCsv(IEnumerable<Bildirim> bildirimler)
    {
        var sb = new StringBuilder();
        Satir(sb, "Planlandı", "Gönderildi", "Yaşlı", "Olay", "Seviye", "Olay açıklaması", "Alıcı", "Tekrar (yükseltme)", "Durum", "Deneme", "Hata");
        foreach (var b in bildirimler)
            Satir(sb,
                b.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm", Tr),
                b.GonderimZamani?.ToString("dd.MM.yyyy HH:mm", Tr),
                $"{b.Olay.Yasli.Ad} {b.Olay.Yasli.Soyad}",
                b.Olay.Tur.GorunenAd(),
                b.Olay.Seviye.GorunenAd(),
                b.Olay.Aciklama,
                b.Bakici is null ? "(silinmiş kullanıcı)" : $"{b.Bakici.Ad} {b.Bakici.Soyad}",
                b.YukseltmeMi ? "Evet" : "Hayır",
                b.Durum.GorunenAd(),
                b.DenemeSayisi.ToString(Tr),
                b.Hata);
        return sb.ToString();
    }
}
