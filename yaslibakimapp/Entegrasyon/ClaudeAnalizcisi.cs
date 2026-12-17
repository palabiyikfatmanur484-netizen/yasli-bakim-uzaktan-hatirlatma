using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;
using YasliBakim.Business.Kurallar;
using YasliBakim.Business.YapayZeka;

namespace yaslibakimapp.Entegrasyon;

/// <summary>
/// appsettings.json "YapayZeka" bölümü. API anahtarı dosyaya YAZILMAZ: "dotnet user-secrets set YapayZeka:ApiKey ..."
/// ya da ANTHROPIC_API_KEY ortam değişkeni. Anahtar yoksa bileşen kapalıdır ve analiz yalnızca kuralla yapılır.
/// </summary>
public class YapayZekaAyarlari
{
    public const string Bolum = "YapayZeka";

    public bool Etkin { get; set; } = true;
    public string Model { get; set; } = "claude-opus-5-5";
    public string? ApiKey { get; set; }
    // "ant auth login" ile oturum açılmış geliştirici makinesinde anahtarsız çalışmak için (SDK profili kendisi bulur).
    public bool OturumProfiliKullan { get; set; }
    public int ZamanAsimiSaniye { get; set; } = 60;
    public int EnFazlaToken { get; set; } = 4000;
}

/// <summary>
/// Anthropic Claude API istemcisi (resmî C# SDK'sı). Tek bir Messages çağrısı: sistem istemi + anonim özet,
/// yanıt JSON şemasıyla sınırlanır (yapılandırılmış çıktı). Hiçbir durumda istisna fırlatmaz; hatayı YapayZekaYaniti'na yazar.
/// Yanıtın içeriği burada değil, iş katmanında doğrulanır.
/// </summary>
public class ClaudeAnalizcisi : IYapayZekaAnalizcisi
{
    // Model bir kategoride reddederse API aynı isteği önerilen yedek modelle yeniden çalıştırır (aynı çağrı içinde).
    private const string YedekModelBetasi = "server-side-fallback-2026-07-01";

    private static readonly Dictionary<string, JsonElement> Sema =
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(AktiviteAnalizKurallari.CiktiSemasi)!;

    private readonly YapayZekaAyarlari _ayar;
    private readonly AnthropicClient? _istemci;
    private readonly ILogger<ClaudeAnalizcisi> _logger;

    public ClaudeAnalizcisi(HttpClient http, IOptions<YapayZekaAyarlari> ayar, IConfiguration yapilandirma, ILogger<ClaudeAnalizcisi> logger)
    {
        _ayar = ayar.Value;
        _logger = logger;
        var anahtar = string.IsNullOrWhiteSpace(_ayar.ApiKey) ? yapilandirma["ANTHROPIC_API_KEY"] : _ayar.ApiKey;
        if (!_ayar.Etkin || (string.IsNullOrWhiteSpace(anahtar) && !_ayar.OturumProfiliKullan))
            return;   // Etkin = false

        _istemci = string.IsNullOrWhiteSpace(anahtar)
            ? new AnthropicClient { HttpClient = http, Timeout = TimeSpan.FromSeconds(_ayar.ZamanAsimiSaniye), MaxRetries = 2 }
            : new AnthropicClient { ApiKey = anahtar, HttpClient = http, Timeout = TimeSpan.FromSeconds(_ayar.ZamanAsimiSaniye), MaxRetries = 2 };
    }

    public bool Etkin => _istemci is not null;

    public async Task<YapayZekaYaniti> AnalizEtAsync(YapayZekaIstegi istek, CancellationToken iptal = default)
    {
        if (_istemci is null)
            return YapayZekaYaniti.Hatali("Yapay zekâ yapılandırılmamış.");

        var parametreler = new MessageCreateParams
        {
            Model = _ayar.Model,
            MaxTokens = _ayar.EnFazlaToken,
            Betas = [YedekModelBetasi],
            Fallbacks = new Default(),
            System = istek.Sistem,
            // Sınıflandırma işi: düşük çaba yeterli (daha az düşünme jetonu, daha kısa süre).
            OutputConfig = new BetaOutputConfig
            {
                Effort = Effort.Low,
                Format = new BetaJsonOutputFormat { Schema = Sema },
            },
            Messages = [new BetaUserMessageParam { Content = istek.Kullanici }],
        };

        try
        {
            var yanit = await _istemci.Beta.Messages.Create(parametreler, iptal);
            string model = yanit.Model;

            if (yanit.StopReason == "refusal")
                return YapayZekaYaniti.Hatali("Model yanıt vermeyi reddetti.", model);
            if (yanit.StopReason == "max_tokens")
                return YapayZekaYaniti.Hatali("Yanıt jeton sınırında kesildi.", model);

            var metin = string.Concat(yanit.Content.Select(b => b.Value).OfType<BetaTextBlock>().Select(t => t.Text));
            return string.IsNullOrWhiteSpace(metin)
                ? YapayZekaYaniti.Hatali("Yanıtta metin yok.", model)
                : YapayZekaYaniti.Tamam(metin, model);
        }
        // En özelden en genele: hangi tür hata olduğu kayıtlarda görünsün.
        catch (AnthropicUnauthorizedException)
        {
            _logger.LogError("Claude API anahtarı geçersiz (401).");
            return YapayZekaYaniti.Hatali("API anahtarı geçersiz.", _ayar.Model);
        }
        catch (AnthropicRateLimitException)
        {
            return YapayZekaYaniti.Hatali("İstek sınırı aşıldı (429); yeniden denemeler de başarısız.", _ayar.Model);
        }
        catch (AnthropicBadRequestException ex)
        {
            _logger.LogError(ex, "Claude API isteği reddetti (400).");
            return YapayZekaYaniti.Hatali("İstek geçersiz (400).", _ayar.Model);
        }
        catch (Anthropic5xxException)
        {
            return YapayZekaYaniti.Hatali("Servis hatası (5xx).", _ayar.Model);
        }
        catch (AnthropicIOException)
        {
            return YapayZekaYaniti.Hatali("Bağlantı hatası.", _ayar.Model);
        }
        catch (AnthropicException ex)
        {
            _logger.LogWarning(ex, "Claude API hatası.");
            return YapayZekaYaniti.Hatali($"API hatası: {ex.GetType().Name}", _ayar.Model);
        }
        catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
        {
            return YapayZekaYaniti.Hatali($"Zaman aşımı ({_ayar.ZamanAsimiSaniye} sn).", _ayar.Model);
        }
    }
}
