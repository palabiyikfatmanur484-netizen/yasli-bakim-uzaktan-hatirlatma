using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using YasliBakim.Business.Entegrasyon;
using yaslibakimapp.Entegrasyon;

namespace YasliBakim.Tests;

// Hafta 9: harici REST servis istemcileri (ntfy, Nominatim). Gerçek servis yerine SahteHttpIsleyici:
// isteğin doğru kurulduğu (adres, gövde, kimlik doğrulama) ve her yanıt türünün doğru yorumlandığı test edilir.
public class EntegrasyonTestleri
{
    private static readonly BildirimMesaji Mesaj = new("yakin-elif-7f3k9q", "ACİL: Ayşe Test", "10:00 acil butona bastı.", 5,
        "https://www.openstreetmap.org/?mlat=39.9&mlon=32.8", ["rotating_light"]);

    private static NtfyBildirimKanali Ntfy(SahteHttpIsleyici isleyici, string? token = null, int zamanAsimi = 10) =>
        new(new HttpClient(isleyici), Options.Create(new NtfyAyarlari { SunucuAdresi = "https://ntfy.test", Token = token, ZamanAsimiSaniye = zamanAsimi }),
            NullLogger<NtfyBildirimKanali>.Instance);

    [Fact]
    public async Task Ntfy_JsonGovdeyleGonderir_IdyiAyristirir()
    {
        var isleyici = SahteHttpIsleyici.Sabit(HttpStatusCode.OK, """{"id":"sTnK2X9a","time":1765900000,"event":"message","topic":"yakin-elif-7f3k9q"}""");

        var sonuc = await Ntfy(isleyici).GonderAsync(Mesaj);

        Assert.Equal((true, "sTnK2X9a"), (sonuc.Basarili, sonuc.HariciId));
        var (istek, govde) = Assert.Single(isleyici.Istekler);
        Assert.Equal((HttpMethod.Post, "https://ntfy.test/"), (istek.Method, istek.RequestUri!.ToString()));
        Assert.Null(istek.Headers.Authorization);                     // anahtar yoksa başlık da yok
        var json = JsonDocument.Parse(govde!).RootElement;
        Assert.Equal("yakin-elif-7f3k9q", json.GetProperty("topic").GetString());
        Assert.Equal("ACİL: Ayşe Test", json.GetProperty("title").GetString());   // Türkçe karakter bozulmadan
        Assert.Equal(5, json.GetProperty("priority").GetInt32());
        Assert.Equal("rotating_light", json.GetProperty("tags")[0].GetString());
        Assert.StartsWith("https://www.openstreetmap.org/", json.GetProperty("click").GetString());
    }

    [Fact]
    public async Task Ntfy_AnahtarVarsaBearerBasligiylaGonderir()
    {
        var isleyici = SahteHttpIsleyici.Sabit(HttpStatusCode.OK, """{"id":"a"}""");

        await Ntfy(isleyici, token: "tk_gizli").GonderAsync(Mesaj);

        Assert.Equal("Bearer tk_gizli", isleyici.Istekler.Single().Istek.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task Ntfy_429_GeciciVeRetryAfterSuresiyle()
    {
        var isleyici = new SahteHttpIsleyici((_, _) =>
        {
            var yanit = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent("""{"code":42901,"http":429,"error":"limit reached: too many requests"}"""),
            };
            yanit.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(90));
            return Task.FromResult(yanit);
        });

        var sonuc = await Ntfy(isleyici).GonderAsync(Mesaj);

        Assert.Equal((false, true, TimeSpan.FromSeconds(90)), (sonuc.Basarili, sonuc.TekrarDenenebilir, sonuc.BeklemeSuresi));
        Assert.Equal("HTTP 429: limit reached: too many requests", sonuc.Hata);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, false)]          // yetkisiz konu / yanlış anahtar: tekrar denemek boşuna
    [InlineData(HttpStatusCode.BadRequest, false)]
    [InlineData(HttpStatusCode.InternalServerError, true)]
    [InlineData(HttpStatusCode.BadGateway, true)]
    public async Task Ntfy_HataKodlari_GeciciVeyaKalici(HttpStatusCode kod, bool tekrarDenenebilir)
    {
        var sonuc = await Ntfy(SahteHttpIsleyici.Sabit(kod, "<html>vekil sunucu hata sayfası</html>")).GonderAsync(Mesaj);

        Assert.False(sonuc.Basarili);
        Assert.Equal(tekrarDenenebilir, sonuc.TekrarDenenebilir);
        Assert.Equal($"HTTP {(int)kod}", sonuc.Hata);            // JSON olmayan gövde çökertmez
    }

    [Fact]
    public async Task Ntfy_ZamanAsimiVeAgHatasi_GeciciSayilir()
    {
        var yavas = new SahteHttpIsleyici(async (_, iptal) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), iptal);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var zamanAsimi = await Ntfy(yavas, zamanAsimi: 1).GonderAsync(Mesaj);
        Assert.Equal((false, true, "Zaman aşımı (1 sn)."), (zamanAsimi.Basarili, zamanAsimi.TekrarDenenebilir, zamanAsimi.Hata));

        var agYok = new SahteHttpIsleyici((_, _) => throw new HttpRequestException("Ad çözümlenemedi"));
        var ag = await Ntfy(agYok).GonderAsync(Mesaj);
        Assert.True(ag.TekrarDenenebilir);
        Assert.Contains("Ad çözümlenemedi", ag.Hata);
    }

    // ---------- Nominatim ----------

    private static NominatimKonumServisi Nominatim(SahteHttpIsleyici isleyici, bool etkin = true) =>
        new(new HttpClient(isleyici), Options.Create(new NominatimAyarlari { Etkin = etkin, SunucuAdresi = "https://nominatim.test", KullaniciAjani = "YasliBakim/test" }),
            NullLogger<NominatimKonumServisi>.Instance);

    [Fact]
    public async Task Nominatim_DisplayNameAyristirilir_SayilarTurkceKulturdeDeNoktali()
    {
        var isleyici = SahteHttpIsleyici.Sabit(HttpStatusCode.OK,
            """{"place_id":1,"lat":"39.92","lon":"32.85","display_name":"Kızılay, Çankaya, Ankara, Türkiye","address":{"city":"Ankara"}}""");
        var onceki = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        try
        {
            Assert.Equal("Kızılay, Çankaya, Ankara, Türkiye", await Nominatim(isleyici).AdresBulAsync(39.92077, 32.85411));
        }
        finally
        {
            CultureInfo.CurrentCulture = onceki;
        }

        var istek = isleyici.Istekler.Single().Istek;
        Assert.Contains("lat=39.92077&lon=32.85411", istek.RequestUri!.Query);
        Assert.Equal("YasliBakim/test", istek.Headers.UserAgent.ToString());    // kullanım politikası
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, """{"error":"Unable to geocode"}""")]      // denizin ortası: sonuç yok
    [InlineData(HttpStatusCode.OK, "bozuk json")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{}")]
    public async Task Nominatim_SonucYoksaVeyaHataliysaNullDoner(HttpStatusCode kod, string govde)
    {
        Assert.Null(await Nominatim(SahteHttpIsleyici.Sabit(kod, govde)).AdresBulAsync(39.9, 32.8));
    }

    [Fact]
    public async Task Nominatim_KapaliysaIstekAtmaz()
    {
        var isleyici = SahteHttpIsleyici.Sabit(HttpStatusCode.OK);

        Assert.Null(await Nominatim(isleyici, etkin: false).AdresBulAsync(39.9, 32.8));
        Assert.Empty(isleyici.Istekler);
    }
}
