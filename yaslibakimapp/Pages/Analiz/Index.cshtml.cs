using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using YasliBakim.Business.Abstract;
using YasliBakim.Business.YapayZeka;
using YasliBakim.Entities.Enums;
using yaslibakimapp.Guvenlik;

namespace yaslibakimapp.Pages.Analiz;

// Hafta 10: aktivite analizi (yapay zekâ bileşeni). Bakıcı yalnızca kendi yaşlılarını görür ve analiz ettirir;
// yönetici hepsini. Bakıcı kimliği oturumdan gelir, formdan gelen yaşlı kimliği serviste sahiplik için denetlenir.
[Authorize(Roles = Roller.YoneticiVeyaBakici)]
public class IndexModel : PageModel
{
    private readonly IAktiviteAnalizService _analizService;
    private readonly IYapayZekaAnalizcisi _yapayZeka;

    public IndexModel(IAktiviteAnalizService analizService, IYapayZekaAnalizcisi yapayZeka)
    {
        _analizService = analizService;
        _yapayZeka = yapayZeka;
    }

    public List<AnalizSatiri> Satirlar { get; private set; } = [];
    public bool YapayZekaEtkin => _yapayZeka.Etkin;

    [TempData]
    public string? Mesaj { get; set; }

    [TempData]
    public string? Hata { get; set; }

    public async Task OnGetAsync()
    {
        Satirlar = await _analizService.SonAnalizlerAsync(User.BakiciId());
    }

    public async Task<IActionResult> OnPostAnalizAsync(int yasliId, CancellationToken iptal)
    {
        try
        {
            var analiz = await _analizService.AnalizEtAsync(yasliId, User.BakiciId(), iptal);
            Mesaj = $"Analiz tamamlandı: {analiz.SonucDuzeyi.GorunenAd()} ({analiz.Kaynak.GorunenAd()}).";
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        return RedirectToPage();
    }
}
