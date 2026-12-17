using YasliBakim.Business.Abstract;

namespace yaslibakimapp.Servisler;

/// <summary>
/// "Giden kutusundaki" bildirimleri 10 saniyede bir harici servise gönderir (Hafta 9).
/// Acil buton isteği bildirimi yalnızca kaydeder ve hemen döner; harici servisin yavaşlığı ya da çökmesi
/// yaşlının ekranını bekletmez. İş mantığı BildirimManager'dadır; bu sınıf yalnızca zamanlayıcıdır.
/// </summary>
public class BildirimGondericiServisi : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BildirimGondericiServisi> _logger;

    public BildirimGondericiServisi(IServiceScopeFactory scopeFactory, ILogger<BildirimGondericiServisi> logger)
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
                // Sıra önemli: önce yeni olaylar için bildirim kayıtları, sonra acil yükseltmeleri, en son gönderim.
                await bildirim.OlayBildirimleriniPlanlaAsync();
                await bildirim.AcilYukseltmeleriIsleAsync();
                var sayi = await bildirim.BekleyenleriGonderAsync(stoppingToken);
                if (sayi > 0)
                    _logger.LogInformation("{Sayi} bildirim işlendi.", sayi);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Bildirim gönderim turu başarısız.");
            }
        }
        while (await zamanlayici.WaitForNextTickAsync(stoppingToken));
    }
}
