namespace YasliBakim.Business.YapayZeka;

/// <summary>Modele gönderilecek istem: sabit sistem metni + anonim özetin JSON'u.</summary>
public record YapayZekaIstegi(string Sistem, string Kullanici);

/// <summary>
/// Modelin ham yanıtı. Başarısızlıkta (ağ, zaman aşımı, kota, ret) Basarili=false ve Hata dolu döner; istisna fırlatılmaz.
/// Yanıtın anlamlı olup olmadığına burada bakılmaz: doğrulama iş katmanında (AktiviteAnalizKurallari.YanitiDogrula).
/// </summary>
public record YapayZekaYaniti(bool Basarili, string? Metin, string? Hata, string? Model)
{
    public static YapayZekaYaniti Tamam(string metin, string? model) => new(true, metin, null, model);
    public static YapayZekaYaniti Hatali(string hata, string? model = null) => new(false, null, hata, model);
}

/// <summary>
/// Büyük dil modeli istemcisi (Hafta 10). Uygulaması sunum katmanında (Anthropic Claude API); testte sahtesiyle değişir.
/// </summary>
public interface IYapayZekaAnalizcisi
{
    // API anahtarı yoksa ya da ayarla kapatılmışsa false: model hiç çağrılmaz, analiz yalnızca kuralla yapılır.
    bool Etkin { get; }

    Task<YapayZekaYaniti> AnalizEtAsync(YapayZekaIstegi istek, CancellationToken iptal = default);
}
