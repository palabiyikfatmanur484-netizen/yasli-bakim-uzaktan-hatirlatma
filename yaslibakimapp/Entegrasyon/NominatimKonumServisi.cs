using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using YasliBakim.Business.Entegrasyon;

namespace yaslibakimapp.Entegrasyon;

/// <summary>
/// OpenStreetMap Nominatim ters kodlama: GET /reverse?format=jsonv2&amp;lat=..&amp;lon=..
/// Yanıttaki "display_name" alanı adres olarak kullanılır; sonuç yoksa yanıt {"error": "Unable to geocode"} olur.
/// Hiçbir durumda istisna fırlatmaz (adres yoksa bildirim koordinatla gider).
/// </summary>
public class NominatimKonumServisi : IKonumServisi
{
    // Kullanım politikası: saniyede en fazla 1 istek. Uygulama genelinde tek kilit (servis her istekte yeniden oluşsa da).
    private static readonly SemaphoreSlim Kilit = new(1, 1);
    private static DateTime _sonIstek = DateTime.MinValue;
    private static readonly TimeSpan EnKisaAralik = TimeSpan.FromSeconds(1);

    private readonly HttpClient _http;
    private readonly NominatimAyarlari _ayarlar;
    private readonly ILogger<NominatimKonumServisi> _logger;

    public NominatimKonumServisi(HttpClient http, IOptions<NominatimAyarlari> ayarlar, ILogger<NominatimKonumServisi> logger)
    {
        _http = http;
        _ayarlar = ayarlar.Value;
        _logger = logger;
    }

    public async Task<string?> AdresBulAsync(double enlem, double boylam, CancellationToken iptal = default)
    {
        if (!_ayarlar.Etkin)
            return null;

        // Sayılar InvariantCulture ile yazılır: Türkçe sistemde 39,92 yazılırsa servis "lat=39,92"yi anlamaz.
        var adres = string.Create(CultureInfo.InvariantCulture,
            $"{_ayarlar.SunucuAdresi.TrimEnd('/')}/reverse?format=jsonv2&lat={enlem:0.######}&lon={boylam:0.######}&zoom=18&accept-language=tr");
        using var istek = new HttpRequestMessage(HttpMethod.Get, adres);
        istek.Headers.UserAgent.ParseAdd(_ayarlar.KullaniciAjani);

        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(TimeSpan.FromSeconds(_ayarlar.ZamanAsimiSaniye));

        await Kilit.WaitAsync(sure.Token).ConfigureAwait(false);
        try
        {
            var bekle = _sonIstek + EnKisaAralik - DateTime.UtcNow;
            if (bekle > TimeSpan.Zero)
                await Task.Delay(bekle, sure.Token);
            _sonIstek = DateTime.UtcNow;

            using var yanit = await _http.SendAsync(istek, sure.Token);
            if (!yanit.IsSuccessStatusCode)
            {
                _logger.LogWarning("Nominatim HTTP {Kod} döndü.", (int)yanit.StatusCode);
                return null;
            }
            var govde = await yanit.Content.ReadFromJsonAsync<NominatimYaniti>(sure.Token);
            if (govde?.Error is not null || string.IsNullOrWhiteSpace(govde?.DisplayName))
                return null;
            // Olay.Adres sütunu 250 karakter.
            return govde.DisplayName.Length > 250 ? govde.DisplayName[..247] + "..." : govde.DisplayName;
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or NotSupportedException
                                   || (ex is OperationCanceledException && !iptal.IsCancellationRequested))
        {
            _logger.LogWarning("Adres bulunamadı ({Hata}); bildirim koordinatla gönderilecek.", ex.Message);
            return null;
        }
        finally
        {
            Kilit.Release();
        }
    }

    private record NominatimYaniti(
        [property: JsonPropertyName("display_name")] string? DisplayName,
        [property: JsonPropertyName("error")] string? Error);
}
