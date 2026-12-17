using YasliBakim.Business.Abstract;

namespace yaslibakimapp.Servisler;

/// <summary>
/// Uygulama açık olduğu sürece 10 dakikada bir, uzun süredir haber alınamayan yaşlılar için "Uzun sessizlik" olayı açar.
/// Eşik saatlerle ölçüldüğü için dakikalık kontrole gerek yok. İş mantığı AnomaliManager'dadır; bu sınıf yalnızca zamanlayıcıdır.
/// </summary>
public class SessizlikKontrolServisi : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SessizlikKontrolServisi> _logger;

    public SessizlikKontrolServisi(IServiceScopeFactory scopeFactory, ILogger<SessizlikKontrolServisi> logger)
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
                // DbContext "scoped" olduğu için her turda yeni bir scope açılır.
                using var scope = _scopeFactory.CreateScope();
                var anomali = scope.ServiceProvider.GetRequiredService<IAnomaliService>();
                var sayi = await anomali.SessizlikleriIsleAsync();
                if (sayi > 0)
                    _logger.LogInformation("{Sayi} yaşlı için uzun sessizlik olayı açıldı.", sayi);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bir turdaki hata servisi durdurmasın; bir sonraki turda tekrar denenir.
                _logger.LogError(ex, "Sessizlik kontrolü başarısız.");
            }
        }
        while (await zamanlayici.WaitForNextTickAsync(stoppingToken));
    }
}
