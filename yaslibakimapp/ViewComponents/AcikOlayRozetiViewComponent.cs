using Microsoft.AspNetCore.Mvc;
using YasliBakim.Business.Abstract;
using yaslibakimapp.Guvenlik;

namespace yaslibakimapp.ViewComponents;

/// <summary>
/// Hafta 11: menüde "Genel bakış" yanında çözülmemiş olay sayısı. Bakıcı yalnızca kendi yaşlılarının olaylarını sayar;
/// açık acil olay varsa rozet kırmızıdır. Her sayfada görünür, yakın hangi sayfadaysa yeni olayı fark eder.
/// </summary>
public class AcikOlayRozetiViewComponent : ViewComponent
{
    private readonly IYakinPaneliService _panel;

    public AcikOlayRozetiViewComponent(IYakinPaneliService panel)
    {
        _panel = panel;
    }

    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await _panel.RozetGetirAsync(UserClaimsPrincipal.BakiciId()));
}
