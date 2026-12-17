namespace YasliBakim.Business.Entegrasyon;

/// <summary>Harici servise gönderilecek bildirim (kanaldan bağımsız).</summary>
/// <param name="Konu">Alıcının abone olduğu kanal / konu (ntfy topic).</param>
/// <param name="Oncelik">1 (en düşük) – 5 (acil).</param>
/// <param name="TiklamaAdresi">Bildirime dokununca açılacak adres (ör. haritada konum).</param>
public record BildirimMesaji(string Konu, string Baslik, string Metin, int Oncelik, string? TiklamaAdresi, IReadOnlyList<string> Etiketler);

/// <summary>
/// Gönderimin sonucu. Hata ikiye ayrılır: geçici (zaman aşımı, 5xx, 429 → yeniden denenir) ve
/// kalıcı (yanlış konu, yetkisiz, 4xx → tekrar denemek sonucu değiştirmez).
/// </summary>
public record GonderimSonucu(bool Basarili, bool TekrarDenenebilir, string? HariciId, string? Hata, TimeSpan? BeklemeSuresi = null)
{
    public static GonderimSonucu Tamam(string? hariciId) => new(true, false, hariciId, null);
    public static GonderimSonucu Gecici(string hata, TimeSpan? bekle = null) => new(false, true, null, hata, bekle);
    public static GonderimSonucu Kalici(string hata) => new(false, false, null, hata);
}

/// <summary>
/// Yakınlara anlık bildirim gönderen harici servis (Hafta 9). Uygulaması sunum katmanında (HttpClient ile);
/// iş katmanı yalnızca bu arayüzü bilir, böylece testte sahte kanal kullanılabilir ve kanal değiştirilebilir.
/// Uygulama istisna fırlatmaz: her hata bir GonderimSonucu olarak döner.
/// </summary>
public interface IBildirimKanali
{
    Task<GonderimSonucu> GonderAsync(BildirimMesaji mesaj, CancellationToken iptal = default);
}
