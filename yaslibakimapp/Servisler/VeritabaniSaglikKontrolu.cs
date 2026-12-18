using Microsoft.Extensions.Diagnostics.HealthChecks;
using YasliBakim.DataAccess.Context;

namespace yaslibakimapp.Servisler;

/// <summary>
/// <c>/saglik</c> uç noktası için: uygulama ayakta ve veritabanına bağlanabiliyor mu? Barındırma ortamı
/// (Docker, Azure App Service, yük dengeleyici) bu adresi yoklayarak örneği yeniden başlatır ya da trafikten çıkarır.
/// Yanıtta yalnızca durum döner; bağlantı dizesi veya hata ayrıntısı dışarı verilmez.
/// </summary>
public class VeritabaniSaglikKontrolu(YasliBakimDbContext context) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext baglam, CancellationToken iptal = default)
    {
        try
        {
            return await context.Database.CanConnectAsync(iptal)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Veritabanına bağlanılamıyor.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Veritabanına bağlanılamıyor.", ex);   // ayrıntı yalnızca günlüğe
        }
    }
}
