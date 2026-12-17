using YasliBakim.Business.Abstract;

namespace yaslibakimapp.Servisler;

/// <summary>
/// Hafta 12 – zamanlanmış görev: saklama süresini (180 gün) aşmış, işlemi bitmiş bildirimleri siler.
/// Uygulama açılırken bir kez, sonra 24 saatte bir çalışır. Tek bir SQL DELETE ile yapılır (kayıtlar belleğe alınmaz).
/// İş mantığı BildirimManager'dadır; bu sınıf yalnızca zamanlayıcıdır.
/// </summary>
public class BildirimTemizlikServisi : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BildirimTemizlikServisi> _logger;

    public BildirimTemizlikServisi(IServiceScopeFactory scopeFactory, ILogger<BildirimTemizlikServisi> logger)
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
                var bildirim = scope.ServiceProvider.GetRequiredService<IBildirimService>();
                var sayi = await bildirim.EskiBildirimleriTemizleAsync();
                if (sayi > 0)
                    _logger.LogInformation("Saklama süresi dolan {Sayi} bildirim kaydı silindi.", sayi);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Bildirim temizliği başarısız.");
            }
        }
        while (await zamanlayici.WaitForNextTickAsync(stoppingToken));
    }
}
