using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using YasliBakim.Business.Abstract;
using YasliBakim.Business.Kurallar;
using YasliBakim.Business.Raporlama;
using YasliBakim.Entities.Concrete;
using yaslibakimapp.Guvenlik;

namespace yaslibakimapp.Pages.Rapor;

// Hafta 12: dönemsel bakım raporu. Bakıcı yalnızca kendi yaşlıları; yönetici hepsi. Yaşlı kimliği sorgu dizgisinden
// gelir, sahiplik serviste denetlenir (atanmamış yaşlı → 403). Dönem yalnızca 7/30/90 olabilir (başkası → 400).
[Authorize(Roles = Roller.YoneticiVeyaBakici)]
public class IndexModel : PageModel
{
    private readonly IRaporService _rapor;

    public IndexModel(IRaporService rapor)
    {
        _rapor = rapor;
    }

    [BindProperty(SupportsGet = true)]
    public int? YasliId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Gun { get; set; } = BakimRaporuKurallari.VarsayilanDonem;

    public List<Yasli> Yaslilar { get; private set; } = [];
    public BakimRaporu? Rapor { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!BakimRaporuKurallari.DonemGecerliMi(Gun))
            return BadRequest("Rapor dönemi 7, 30 ya da 90 gün olmalı.");
        Yaslilar = await _rapor.RaporYaslilariAsync(User.BakiciId());
        YasliId ??= Yaslilar.FirstOrDefault()?.Id;
        if (YasliId is null)
            return Page();
        return await RaporAlAsync(YasliId.Value, r => { Rapor = r; return Page(); });
    }

    public async Task<IActionResult> OnGetCsvAsync()
    {
        if (YasliId is null || !BakimRaporuKurallari.DonemGecerliMi(Gun))
            return BadRequest();
        return await RaporAlAsync(YasliId.Value, r =>
            File(CsvYazici.Kodla(CsvYazici.RaporCsv(r)), "text/csv; charset=utf-8",
                $"bakim-raporu-{r.YasliId}-{r.Gun}gun-{r.Bitis.AddDays(-1):yyyyMMdd}.csv"));
    }

    private async Task<IActionResult> RaporAlAsync(int yasliId, Func<BakimRaporu, IActionResult> sonuc)
    {
        try
        {
            return sonuc(await _rapor.BakimRaporuAsync(yasliId, Gun, User.BakiciId()));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
