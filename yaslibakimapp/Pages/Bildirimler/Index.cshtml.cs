using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using YasliBakim.Business.Abstract;
using YasliBakim.Business.Kurallar;
using YasliBakim.Business.Raporlama;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;
using yaslibakimapp.Guvenlik;

namespace yaslibakimapp.Pages.Bildirimler;

// Hafta 12: bildirim geçmişi. Kime, ne zaman, hangi olay için bildirim gitti, ulaştı mı, kaç deneme yapıldı.
// Bakıcı yalnızca kendi yaşlılarının olaylarına ait bildirimleri görür; yönetici hepsini. CSV ile dışa aktarılır.
[Authorize(Roles = Roller.YoneticiVeyaBakici)]
public class IndexModel : PageModel
{
    private readonly IRaporService _rapor;

    public IndexModel(IRaporService rapor)
    {
        _rapor = rapor;
    }

    [BindProperty(SupportsGet = true)] public int? YasliId { get; set; }
    [BindProperty(SupportsGet = true)] public BildirimDurumu? Durum { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? Baslangic { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? Bitis { get; set; }      // dahil (gün sonuna kadar)
    [BindProperty(SupportsGet = true)] public int Sayfa { get; set; } = 1;

    public List<Yasli> Yaslilar { get; private set; } = [];
    public BildirimSayfasi? Sonuc { get; private set; }
    public string? Hata { get; private set; }
    public int SaklamaGun => (int)BildirimKurallari.SaklamaSuresi.TotalDays;

    // Bitiş günü dahil: sorguda "ertesi gün 00:00'dan önce" olur. Takvimin son günü (31.12.9999) seçilirse ertesi gün
    // yoktur; bu "üst sınır yok" demektir (Hafta 13 düzeltmesi: eskiden AddDays(1) taşıyordu).
    private BildirimSorgusu Sorgu() => new(YasliId, Durum,
        Baslangic?.ToDateTime(TimeOnly.MinValue),
        Bitis is { } b && b < DateOnly.MaxValue ? b.AddDays(1).ToDateTime(TimeOnly.MinValue) : null);

    // İş katmanı kullanıcıya gösterilecek doğrulama hatalarını düz ArgumentException ile bildirir. Türetilmiş türler
    // (ArgumentOutOfRangeException, ArgumentNullException) programlama hatasıdır: kullanıcıya teknik mesaj gösterilmez,
    // hata olarak günlüğe düşer (Hafta 13: geniş catch bir taşma hatasını "doğrulama mesajı" gibi gizliyordu).
    private static bool DogrulamaHatasiMi(Exception ex) => ex.GetType() == typeof(ArgumentException);

    public Dictionary<string, string> Rota(int? sayfa = null) => new()
    {
        ["YasliId"] = YasliId?.ToString() ?? "",
        ["Durum"] = Durum?.ToString() ?? "",
        ["Baslangic"] = Baslangic?.ToString("yyyy-MM-dd") ?? "",
        ["Bitis"] = Bitis?.ToString("yyyy-MM-dd") ?? "",
        ["Sayfa"] = (sayfa ?? Sayfa).ToString(),
    };

    public async Task<IActionResult> OnGetAsync()
    {
        Yaslilar = await _rapor.RaporYaslilariAsync(User.BakiciId());
        if (!ModelState.IsValid)
        {
            Hata = "Süzgeçte geçersiz bir değer var.";
            return Page();
        }
        try
        {
            Sonuc = await _rapor.BildirimGecmisiAsync(Sorgu(), Sayfa, User.BakiciId());
        }
        catch (ArgumentException ex) when (DogrulamaHatasiMi(ex))
        {
            Hata = ex.Message;
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        return Page();
    }

    public async Task<IActionResult> OnGetCsvAsync()
    {
        if (!ModelState.IsValid)
            return BadRequest();
        try
        {
            var (kayitlar, kesildi) = await _rapor.BildirimleriDisaAktarAsync(Sorgu(), User.BakiciId());
            if (kesildi)
                Response.Headers["X-Kesildi"] = "true";   // dosya ilk N kayıtla sınırlı (sunucu belleğini korumak için)
            return File(CsvYazici.Kodla(CsvYazici.BildirimCsv(kayitlar)), "text/csv; charset=utf-8", "bildirim-gecmisi.csv");
        }
        catch (ArgumentException ex) when (DogrulamaHatasiMi(ex))
        {
            return BadRequest();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
