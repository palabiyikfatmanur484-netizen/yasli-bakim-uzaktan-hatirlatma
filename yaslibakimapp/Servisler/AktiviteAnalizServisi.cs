using YasliBakim.Business.Abstract;

namespace yaslibakimapp.Servisler;

/// <summary>
/// Saatte bir, son 24 saatte analiz edilmemiş yaşlıların aktivite analizini yapar (Hafta 10, yapay zekâ bileşeni).
/// Bir yaşlı günde en çok bir kez otomatik analiz edilir, böylece model çağrısı sayısı (maliyet) sınırlı kalır.
/// İş mantığı AktiviteAnalizManager'dadır; bu sınıf yalnızca zamanlayıcıdır.
/// </summary>
public class AktiviteAnalizServisi : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AktiviteAnalizServisi> _logger;

    public AktiviteAnalizServisi(IServiceScopeFactory scopeFactory, ILogger<AktiviteAnalizServisi> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var zamanlayici = new PeriodicTimer(Aralik);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var analiz = scope.ServiceProvider.GetRequiredService<IAktiviteAnalizService>();
                var sayi = await analiz.OtomatikAnalizEtAsync(stoppingToken);
                if (sayi > 0)
                    _logger.LogInformation("{Sayi} yaşlının aktivite analizi yapıldı.", sayi);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bir turdaki hata servisi durdurmasın; bir sonraki turda tekrar denenir.
                _logger.LogError(ex, "Aktivite analizi turu başarısız.");
            }
        }
        while (await zamanlayici.WaitForNextTickAsync(stoppingToken));
    }
}
