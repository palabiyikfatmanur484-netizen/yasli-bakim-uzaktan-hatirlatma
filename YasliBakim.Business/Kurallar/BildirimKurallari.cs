using System.Globalization;
using System.Text.RegularExpressions;
using YasliBakim.Business.Entegrasyon;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Kurallar;

/// <summary>
/// Konum ve bildirim iş kuralları (Hafta 9): yeniden deneme, konu adı, konum doğrulama ve mesaj metni.
/// </summary>
public static partial class BildirimKurallari
{
    // Geçici hatada en fazla bu kadar deneme yapılır; sonra bildirim "Başarısız" kalır ve panelde görünür.
    public const int EnFazlaDeneme = 3;

    // Denemeler arası bekleme katlanarak artar: 30 sn, 60 sn, 120 sn... (servisi hata anında yüklenmeyle boğmamak için).
    public static TimeSpan BeklemeSuresi(int yapilanDeneme) => TimeSpan.FromSeconds(30 * Math.Pow(2, Math.Max(0, yapilanDeneme - 1)));

    // Bir turda en fazla bu kadar bildirim gönderilir (harici servisin hız sınırına takılmamak için).
    public const int TurBasinaEnFazla = 20;

    // ntfy konu adı kuralı: harf, rakam, _ ve -; 64 karaktere kadar. Tahmin edilmesin diye en az 8 karakter istenir.
    [GeneratedRegex("^[A-Za-z0-9_-]{8,64}$")]
    private static partial Regex KonuDeseni();

    public static bool KonuGecerliMi(string? konu) => konu is not null && KonuDeseni().IsMatch(konu);

    // Tarayıcının bildirdiği doğruluk bundan kötüyse (ör. IP'den tahmin, 5 km) konum kaydedilir ama "yaklaşık" yazılır.
    public const double YaklasikKonumEsigiMetre = 1000;

    public static bool KonumGecerliMi(double enlem, double boylam) =>
        enlem is >= -90 and <= 90 && boylam is >= -180 and <= 180 && !(enlem == 0 && boylam == 0);

    public static int Oncelik(OlaySeviyesi seviye) => seviye switch
    {
        OlaySeviyesi.Kritik => 5,
        OlaySeviyesi.Yuksek => 4,
        OlaySeviyesi.Orta => 3,
        _ => 2,
    };

    public static string HaritaAdresi(double enlem, double boylam) =>
        string.Create(CultureInfo.InvariantCulture, $"https://www.openstreetmap.org/?mlat={enlem:0.######}&mlon={boylam:0.######}#map=17/{enlem:0.######}/{boylam:0.######}");

    /// <summary>
    /// Konumun ekranda ve bildirimde gösterilecek metni. Sıra: çözümlenen adres → koordinat → kayıtlı ev adresi.
    /// Konum alınamadıysa yakın yine de nereye gideceğini bilsin diye yaşlının kayıtlı adresi yazılır.
    /// </summary>
    public static string KonumMetni(Olay olay)
    {
        if (olay.KonumVarMi)
        {
            var yer = olay.Adres ?? string.Create(CultureInfo.InvariantCulture, $"{olay.Enlem:0.#####}, {olay.Boylam:0.#####}");
            var yaklasik = olay.KonumDogrulugu > YaklasikKonumEsigiMetre ? " (yaklaşık)" : "";
            return yer + yaklasik;
        }
        return string.IsNullOrWhiteSpace(olay.Yasli?.Adres)
            ? "alınamadı"
            : $"alınamadı; kayıtlı adres: {olay.Yasli.Adres}";
    }

    public static BildirimMesaji MesajOlustur(Olay olay, string konu)
    {
        var kisi = $"{olay.Yasli.Ad} {olay.Yasli.Soyad}";
        var acil = olay.Tur == OlayTuru.AcilButon;
        var baslik = acil ? $"ACİL: {kisi}" : $"{olay.Seviye.GorunenAd()}: {kisi}";
        var metin = acil
            ? $"{olay.OlusmaZamani:HH:mm} acil butona bastı. Konum: {KonumMetni(olay)}."
            : $"{olay.OlusmaZamani:dd.MM HH:mm} {olay.Tur.GorunenAd()}: {olay.Aciklama}";
        if (acil && !string.IsNullOrWhiteSpace(olay.Yasli.Telefon))
            metin += $" Telefon: {olay.Yasli.Telefon}";

        return new BildirimMesaji(
            Konu: konu,
            Baslik: baslik,
            Metin: metin,
            Oncelik: Oncelik(olay.Seviye),
            TiklamaAdresi: olay.KonumVarMi ? HaritaAdresi(olay.Enlem!.Value, olay.Boylam!.Value) : null,
            Etiketler: acil ? ["rotating_light"] : ["warning"]);
    }
}
