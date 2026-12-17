using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using YasliBakim.Business.Abstract;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;
using yaslibakimapp.Guvenlik;

namespace yaslibakimapp.Pages;

// Yakın paneli: yönetici her yaşlıyı, bakıcı yalnızca kendisine atanmış yaşlıları görür.
[Authorize(Roles = Roller.YoneticiVeyaBakici)]
public class IndexModel : PageModel
{
    private readonly IYasliService _yasliService;
    private readonly IBakiciService _bakiciService;
    private readonly IHatirlatmaService _hatirlatmaService;
    private readonly IOlayService _olayService;
    private readonly IYakinPaneliService _panel;

    public IndexModel(IYasliService yasliService, IBakiciService bakiciService,
        IHatirlatmaService hatirlatmaService, IOlayService olayService, IYakinPaneliService panel)
    {
        _yasliService = yasliService;
        _bakiciService = bakiciService;
        _hatirlatmaService = hatirlatmaService;
        _olayService = olayService;
        _panel = panel;
    }

    public List<(Yasli Yasli, List<Hatirlatma> Bugun)> Yaslilar { get; } = new();
    public List<Olay> AcikOlaylar { get; private set; } = new();

    // Hafta 11: yaşlı başına durum kartları (en çok ilgi isteyen önce).
    public List<YasliDurumKarti> Kartlar { get; private set; } = new();
    public DateTime Simdi { get; private set; }

    // Olay filtresi (Hafta 10). Adres çubuğunda durur (?FiltreTur=Sessizlik): filtreli liste yer imine eklenebilir,
    // işlem sonrası yönlendirmede de korunur. Geçersiz değer (ör. FiltreTur=99) filtre yok sayılır.
    [BindProperty(SupportsGet = true)]
    public int? FiltreYasli { get; set; }

    [BindProperty(SupportsGet = true)]
    public OlayTuru? FiltreTur { get; set; }

    [BindProperty(SupportsGet = true)]
    public OlaySeviyesi? FiltreSeviye { get; set; }

    public bool FiltreVar => FiltreYasli is not null || FiltreTur is not null || FiltreSeviye is not null;

    // Formların adresine ve yönlendirmeye eklenen filtre değerleri (boş olanlar eklenmez).
    public Dictionary<string, string> FiltreRotasi
    {
        get
        {
            var rota = new Dictionary<string, string>();
            if (FiltreYasli is not null) rota[nameof(FiltreYasli)] = FiltreYasli.Value.ToString();
            if (FiltreTur is not null) rota[nameof(FiltreTur)] = FiltreTur.Value.ToString();
            if (FiltreSeviye is not null) rota[nameof(FiltreSeviye)] = FiltreSeviye.Value.ToString();
            return rota;
        }
    }

    // Olayla yalnızca bakıcı ilgilenir; yönetici olayları görür ama işaretlemez (Hafta 7'deki "yönetici yalnızca görüntüler" ilkesi).
    public bool OlayIsaretleyebilir => User.BakiciId() is not null;

    [TempData]
    public string? Mesaj { get; set; }

    [TempData]
    public string? Hata { get; set; }

    public async Task OnGetAsync()
    {
        // Filtre sunucuda uygulanır; bakıcının göremeyeceği kayıtlar sayfaya hiç gelmez.
        var bakiciId = User.BakiciId();
        Kartlar = await _panel.KartlariGetirAsync(bakiciId);
        Simdi = DateTime.Now;
        var yaslilar = bakiciId is null
            ? await _yasliService.TumunuGetirAsync()
            : await _bakiciService.YaslilariGetirAsync(bakiciId.Value);

        foreach (var y in yaslilar)
        {
            var detay = await _yasliService.DetayGetirAsync(y.Id);
            Yaslilar.Add((detay!, await _hatirlatmaService.BugunkuHatirlatmalarAsync(y.Id)));
        }

        // Tanımsız sayı (ör. FiltreSeviye=9) enum'a dönüşebildiği için ayrıca kontrol edilir.
        if (FiltreTur is { } tur && !Enum.IsDefined(tur)) FiltreTur = null;
        if (FiltreSeviye is { } seviye && !Enum.IsDefined(seviye)) FiltreSeviye = null;

        // Yaşlı filtresi bakıcı filtresinin üstüne eklenir: atanmamış bir yaşlının Id'si yazılırsa liste boş gelir.
        AcikOlaylar = await _olayService.AcikOlaylarAsync(bakiciId, FiltreYasli, FiltreTur, FiltreSeviye);
    }

    public Task<IActionResult> OnPostGorulduAsync(int olayId) =>
        OlayIsleAsync(b => _olayService.GorulduIsaretleAsync(olayId, b), "Olay görüldü olarak işaretlendi; ilgilenen olarak siz görünüyorsunuz.");

    public Task<IActionResult> OnPostCozulduAsync(int olayId) =>
        OlayIsleAsync(b => _olayService.CozulduIsaretleAsync(olayId, b), "Olay çözüldü ve listeden kaldırıldı.");

    public Task<IActionResult> OnPostTopluCozAsync(List<int> olayIdler) =>
        OlayIsleAsync(async b =>
        {
            var sayi = await _olayService.TopluCozAsync(olayIdler, b);
            return $"{sayi} olay çözüldü ve listeden kaldırıldı.";
        });

    private Task<IActionResult> OlayIsleAsync(Func<int, Task> islem, string basariMesaji) =>
        OlayIsleAsync(async b => { await islem(b); return basariMesaji; });

    private async Task<IActionResult> OlayIsleAsync(Func<int, Task<string>> islem)
    {
        // Bakıcı kimliği formdan değil oturumdan; atanmış olup olmadığını servis kontrol eder.
        if (User.BakiciId() is not { } bakiciId)
            return Forbid();

        try
        {
            Mesaj = await islem(bakiciId);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or ArgumentException)
        {
            Hata = ex.Message;
        }
        // Bakıcı filtreli listede çalışıyorsa işlemden sonra aynı filtreye döner.
        var rota = new RouteValueDictionary();
        foreach (var (ad, deger) in FiltreRotasi)
            rota[ad] = deger;
        return RedirectToPage(rota);
    }
}
