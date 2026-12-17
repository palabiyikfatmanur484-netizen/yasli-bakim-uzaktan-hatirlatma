using System.Net;
using YasliBakim.Business.Entegrasyon;

namespace YasliBakim.Tests;

/// <summary>
/// Harici servis yerine geçen HTTP işleyici: gelen istekleri kaydeder, verilen yanıtı döner.
/// Testler gerçek internete çıkmaz; ntfy / Nominatim'in davranışı (başarı, 429, 403, zaman aşımı) burada taklit edilir.
/// </summary>
public class SahteHttpIsleyici : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _yanitla;
    public List<(HttpRequestMessage Istek, string? Govde)> Istekler { get; } = new();

    public SahteHttpIsleyici(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> yanitla)
    {
        _yanitla = yanitla;
    }

    public static SahteHttpIsleyici Sabit(HttpStatusCode kod, string govde = "{}") =>
        new((_, _) => Task.FromResult(new HttpResponseMessage(kod) { Content = new StringContent(govde, System.Text.Encoding.UTF8, "application/json") }));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var govde = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Istekler.Add((request, govde));
        return await _yanitla(request, cancellationToken);
    }
}

/// <summary>Gönderilen mesajları biriktiren, istenen sonucu dönen sahte bildirim kanalı.</summary>
public class SahteBildirimKanali : IBildirimKanali
{
    public List<BildirimMesaji> Gonderilenler { get; } = new();
    public Func<BildirimMesaji, GonderimSonucu> Sonuc { get; set; } = _ => GonderimSonucu.Tamam("sahte-id");

    public Task<GonderimSonucu> GonderAsync(BildirimMesaji mesaj, CancellationToken iptal = default)
    {
        Gonderilenler.Add(mesaj);
        return Task.FromResult(Sonuc(mesaj));
    }
}

public class SahteKonumServisi : IKonumServisi
{
    public string? Adres { get; set; } = "Örnek Mah. Deneme Sk. No:1, Ankara";
    public int CagriSayisi { get; private set; }

    public Task<string?> AdresBulAsync(double enlem, double boylam, CancellationToken iptal = default)
    {
        CagriSayisi++;
        return Task.FromResult(Adres);
    }
}

/// <summary>
/// Büyük dil modeli yerine geçen sahte (Hafta 10). Gönderilen istemleri kaydeder, ayarlanan yanıtı döner.
/// Testler gerçek API'ye çıkmaz, ücret oluşmaz; boş, bozuk, tutarsız ya da hatalı yanıtlar burada taklit edilir.
/// </summary>
public class SahteYapayZeka : YasliBakim.Business.YapayZeka.IYapayZekaAnalizcisi
{
    public bool Etkin { get; set; }
    public List<YasliBakim.Business.YapayZeka.YapayZekaIstegi> Istekler { get; } = new();
    public Func<YasliBakim.Business.YapayZeka.YapayZekaIstegi, YasliBakim.Business.YapayZeka.YapayZekaYaniti> Yanit { get; set; } =
        _ => YasliBakim.Business.YapayZeka.YapayZekaYaniti.Tamam("""{"anomali_var":false,"duzey":"yok","gerekceler":[],"oneri":""}""", "sahte-model");

    public Task<YasliBakim.Business.YapayZeka.YapayZekaYaniti> AnalizEtAsync(YasliBakim.Business.YapayZeka.YapayZekaIstegi istek, CancellationToken iptal = default)
    {
        Istekler.Add(istek);
        return Task.FromResult(Yanit(istek));
    }
}
