using System.Net;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

/// <summary>
/// Hafta 10: Genel Bakış'taki olay filtresi ve toplu kapatma, gerçek HTTP istekleriyle (giriş, CSRF token, rol).
/// </summary>
public class OlaySayfaTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public OlaySayfaTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Redirect, (await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola)).StatusCode);
        return istemci;
    }

    private int OlayEkle(string yasliAdi, OlayTuru tur, string aciklama) => _fabrika.Sorgula(c =>
    {
        var olay = new Olay
        {
            YasliId = c.Yaslilar.Single(y => y.Ad == yasliAdi).Id, Tur = tur, Seviye = OlaySeviyesi.Yuksek,
            Aciklama = aciklama, OlusmaZamani = DateTime.Now,
        };
        c.Olaylar.Add(olay);
        c.SaveChanges();
        return olay.Id;
    });

    private OlayDurumu Durum(int olayId) => _fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == olayId).Durum);

    // Aynı adla birden çok alan (olayIdler=1&olayIdler=2) gönderilebilsin diye sözlük yerine liste.
    private static async Task<HttpResponseMessage> TopluCozAsync(HttpClient istemci, string adres, params int[] olayIdler)
    {
        var alanlar = olayIdler.Select(id => new KeyValuePair<string, string>("olayIdler", id.ToString())).ToList();
        alanlar.Add(new("__RequestVerificationToken", await UygulamaFabrikasi.TokenAlAsync(istemci, "/")));
        return await istemci.PostAsync(adres, new FormUrlEncodedContent(alanlar));
    }

    [Fact]
    public async Task Filtre_YalnizcaSecilenTuruGosterir_TopluKapatmaFiltreyeGeriDoner()
    {
        var sessiz1 = OlayEkle("Hasan", OlayTuru.Sessizlik, "SAYFA-SESSIZ-1");
        var sessiz2 = OlayEkle("Hasan", OlayTuru.Sessizlik, "SAYFA-SESSIZ-2");
        var acil = OlayEkle("Hasan", OlayTuru.AcilButon, "SAYFA-ACIL");
        var murat = await GirisliAsync("murat@ornek.test");

        var filtreli = WebUtility.HtmlDecode(await murat.GetStringAsync("/?FiltreTur=Sessizlik"));
        Assert.Contains("SAYFA-SESSIZ-1", filtreli);
        Assert.Contains("SAYFA-SESSIZ-2", filtreli);
        Assert.DoesNotContain("SAYFA-ACIL", filtreli);
        Assert.Contains("filtreli", filtreli);

        // Geçersiz filtre değeri sayfayı bozmaz, filtre yok sayılır.
        Assert.Contains("SAYFA-ACIL", WebUtility.HtmlDecode(await murat.GetStringAsync("/?FiltreTur=99")));

        var yanit = await TopluCozAsync(murat, "/?handler=TopluCoz&FiltreTur=Sessizlik", sessiz1, sessiz2);

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Contains("FiltreTur=Sessizlik", yanit.Headers.Location!.OriginalString);
        Assert.Equal((OlayDurumu.Cozuldu, OlayDurumu.Cozuldu, OlayDurumu.Acik), (Durum(sessiz1), Durum(sessiz2), Durum(acil)));
        Assert.Contains("2 olay çözüldü", WebUtility.HtmlDecode(await murat.GetStringAsync(yanit.Headers.Location.OriginalString)));
    }

    [Fact]
    public async Task TopluKapatma_ListeyeBaskasininOlayiEklenirseHicbiriKapanmaz()
    {
        var kendi = OlayEkle("Hasan", OlayTuru.KacirilanHatirlatma, "SAYFA-KENDI");
        var yabanci = OlayEkle("Ayşe", OlayTuru.Sessizlik, "SAYFA-YABANCI");      // Murat Ayşe'ye atanmamış
        var murat = await GirisliAsync("murat@ornek.test");

        var yanit = await TopluCozAsync(murat, "/?handler=TopluCoz", kendi, yabanci);

        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString ?? "");
        Assert.Equal((OlayDurumu.Acik, OlayDurumu.Acik), (Durum(kendi), Durum(yabanci)));
    }

    [Fact]
    public async Task Yonetici_FiltreyiKullanir_AmaTopluKapatmaYapamaz()
    {
        var olay = OlayEkle("Fatma", OlayTuru.Sessizlik, "SAYFA-YONETICI");
        var yonetici = await GirisliAsync("yonetici@ornek.test");

        var sayfa = WebUtility.HtmlDecode(await yonetici.GetStringAsync("/?FiltreTur=Sessizlik"));
        Assert.Contains("SAYFA-YONETICI", sayfa);
        Assert.DoesNotContain("toplu-form", sayfa);

        var yanit = await TopluCozAsync(yonetici, "/?handler=TopluCoz", olay);
        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString ?? "");
        Assert.Equal(OlayDurumu.Acik, Durum(olay));
    }
}
