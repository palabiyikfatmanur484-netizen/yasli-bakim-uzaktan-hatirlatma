using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using YasliBakim.Business.Entegrasyon;

namespace yaslibakimapp.Entegrasyon;

/// <summary>
/// ntfy (https://ntfy.sh) REST API ile anlık bildirim. Yakın, telefonundaki ntfy uygulamasında kendi konusuna abone olur.
/// İstek: POST {sunucu}/ gövde JSON {topic, title, message, priority, tags, click}.
/// Yanıt: 200 + {"id": "...", ...} ya da hata durumunda {"code": 40301, "http": 403, "error": "..."}.
/// JSON ile gönderim seçildi: Türkçe karakterli başlık HTTP başlığında (header) taşınamaz, JSON gövdede sorun olmaz.
/// </summary>
public class NtfyBildirimKanali : IBildirimKanali
{
    private readonly HttpClient _http;
    private readonly NtfyAyarlari _ayarlar;
    private readonly ILogger<NtfyBildirimKanali> _logger;

    public NtfyBildirimKanali(HttpClient http, IOptions<NtfyAyarlari> ayarlar, ILogger<NtfyBildirimKanali> logger)
    {
        _http = http;
        _ayarlar = ayarlar.Value;
        _logger = logger;
    }

    public async Task<GonderimSonucu> GonderAsync(BildirimMesaji mesaj, CancellationToken iptal = default)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, _ayarlar.SunucuAdresi.TrimEnd('/') + "/")
        {
            Content = JsonContent.Create(new NtfyIstegi(mesaj.Konu, mesaj.Baslik, mesaj.Metin, mesaj.Oncelik,
                mesaj.Etiketler, mesaj.TiklamaAdresi)),
        };
        // API kimlik doğrulama: anahtar varsa "Authorization: Bearer ..." başlığıyla gönderilir; kodda/depoda tutulmaz.
        if (!string.IsNullOrWhiteSpace(_ayarlar.Token))
            istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _ayarlar.Token);

        // Zaman aşımı istek başına: servis cevap vermezse arka plan turu sonsuza kadar beklemez.
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(TimeSpan.FromSeconds(_ayarlar.ZamanAsimiSaniye));

        HttpResponseMessage yanit;
        try
        {
            yanit = await _http.SendAsync(istek, sure.Token);
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            return GonderimSonucu.Gecici($"Zaman aşımı ({_ayarlar.ZamanAsimiSaniye} sn).");
        }
        catch (HttpRequestException ex)
        {
            // Ağ yok, DNS çözülemedi, bağlantı reddedildi: geçici kabul edilir.
            return GonderimSonucu.Gecici("Bağlantı hatası: " + ex.Message);
        }

        using (yanit)
        {
            if (yanit.IsSuccessStatusCode)
            {
                var govde = await OkuAsync<NtfyYaniti>(yanit, iptal);
                return GonderimSonucu.Tamam(govde?.Id);
            }

            var hata = await OkuAsync<NtfyHatasi>(yanit, iptal);
            var aciklama = $"HTTP {(int)yanit.StatusCode}" + (hata?.Error is { } e ? $": {e}" : "");
            _logger.LogWarning("ntfy gönderimi başarısız: {Aciklama}", aciklama);

            return yanit.StatusCode switch
            {
                // Hız sınırı: sunucu ne kadar bekleneceğini söylüyorsa ona uyulur.
                HttpStatusCode.TooManyRequests => GonderimSonucu.Gecici(aciklama, yanit.Headers.RetryAfter?.Delta),
                >= HttpStatusCode.InternalServerError => GonderimSonucu.Gecici(aciklama),
                HttpStatusCode.RequestTimeout => GonderimSonucu.Gecici(aciklama),
                // 400 (geçersiz konu), 401/403 (yetkisiz konu, yanlış anahtar) vb.: tekrar denemek sonucu değiştirmez.
                _ => GonderimSonucu.Kalici(aciklama),
            };
        }
    }

    // Yanıt gövdesi beklenen JSON değilse (ör. araya giren bir vekil sunucunun HTML hata sayfası) null döner.
    private static async Task<T?> OkuAsync<T>(HttpResponseMessage yanit, CancellationToken iptal) where T : class
    {
        try
        {
            return await yanit.Content.ReadFromJsonAsync<T>(iptal);
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private record NtfyIstegi(
        [property: JsonPropertyName("topic")] string Topic,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("message")] string Message,
        [property: JsonPropertyName("priority")] int Priority,
        [property: JsonPropertyName("tags")] IReadOnlyList<string> Tags,
        [property: JsonPropertyName("click"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Click);

    private record NtfyYaniti([property: JsonPropertyName("id")] string? Id);

    private record NtfyHatasi([property: JsonPropertyName("error")] string? Error);
}
