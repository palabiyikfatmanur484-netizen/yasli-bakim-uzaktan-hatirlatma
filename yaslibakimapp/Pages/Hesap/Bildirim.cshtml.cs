using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using YasliBakim.Business.Abstract;
using yaslibakimapp.Guvenlik;

namespace yaslibakimapp.Pages.Hesap;

// Hafta 9: bakıcının kendi bildirim ayarı. Bakıcı kimliği oturumdan; başkasının ayarı değiştirilemez.
[Authorize(Roles = Roller.Bakici)]
public class BildirimModel : PageModel
{
    private readonly IBildirimService _bildirimService;

    public BildirimModel(IBildirimService bildirimService)
    {
        _bildirimService = bildirimService;
    }

    [BindProperty]
    public string? Konu { get; set; }

    [TempData]
    public string? Mesaj { get; set; }

    [TempData]
    public string? Hata { get; set; }

    public async Task OnGetAsync()
    {
        Konu = await _bildirimService.KonuGetirAsync(User.BakiciId()!.Value);
    }

    public async Task<IActionResult> OnPostKaydetAsync()
    {
        try
        {
            await _bildirimService.KonuGuncelleAsync(User.BakiciId()!.Value, Konu);
            Mesaj = string.IsNullOrWhiteSpace(Konu) ? "Harici bildirimler kapatıldı." : "Bildirim konusu kaydedildi.";
            return RedirectToPage();
        }
        catch (ArgumentException ex)
        {
            Hata = ex.Message;
            return Page();
        }
    }

    public async Task<IActionResult> OnPostTestAsync(CancellationToken iptal)
    {
        var sonuc = await _bildirimService.TestGonderAsync(User.BakiciId()!.Value, iptal);
        if (sonuc.Basarili)
            Mesaj = "Test bildirimi gönderildi. Telefonunuza ulaştıysa ayar doğru.";
        else
            Hata = "Test bildirimi gönderilemedi: " + sonuc.Hata;
        return RedirectToPage();
    }
}
