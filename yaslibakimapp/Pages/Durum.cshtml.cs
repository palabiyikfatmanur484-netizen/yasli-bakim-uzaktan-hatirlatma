using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace yaslibakimapp.Pages;

/// <summary>
/// Hata durum kodları (404, 400 …) için Türkçe sayfa. <c>UseStatusCodePagesWithReExecute</c> isteği buraya yeniden
/// yönlendirir; durum kodu korunur (arama motoru ve testler 404'ü 404 olarak görür).
/// </summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class DurumModel : PageModel
{
    public int Kod { get; private set; }

    public (string Baslik, string Aciklama) Metin => Kod switch
    {
        404 => ("Sayfa bulunamadı", "Aradığınız sayfa ya da kayıt yok veya kaldırılmış olabilir."),
        400 => ("İstek anlaşılamadı", "Gönderilen bilgilerde bir sorun var. Lütfen formu kontrol edip tekrar deneyin."),
        405 => ("Bu işlem yapılamaz", "Bu sayfa bu şekilde kullanılamıyor."),
        _ => ("Bir sorun oluştu", "İsteğiniz tamamlanamadı."),
    };

    public void OnGet(int kod)
    {
        Kod = kod;
        // Adres doğrudan açılırsa da doğru kod dönsün (yeniden yürütmede kod zaten ayarlıdır).
        if (kod is >= 400 and <= 599)
            Response.StatusCode = kod;
    }
}
