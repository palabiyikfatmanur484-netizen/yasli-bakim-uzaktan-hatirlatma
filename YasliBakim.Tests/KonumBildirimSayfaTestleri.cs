using System.Net;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

/// <summary>
/// Hafta 9: konum ve bildirim akışı gerçek HTTP istekleriyle: yaşlı konumla acil butona basar → olay + bildirim kayıtları →
/// bakıcı panelde konumu görür; bakıcı bildirim konusunu ayarlar ve test bildirimi gönderir (sahte kanal).
/// </summary>
public class KonumBildirimSayfaTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public KonumBildirimSayfaTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Redirect, (await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola)).StatusCode);
        return istemci;
    }

    private static async Task<HttpResponseMessage> FormGonderAsync(HttpClient istemci, string sayfa, string adres, Dictionary<string, string> alanlar)
    {
        alanlar["__RequestVerificationToken"] = await UygulamaFabrikasi.TokenAlAsync(istemci, sayfa);
        return await istemci.PostAsync(adres, new FormUrlEncodedContent(alanlar));
    }

    [Fact]
    public async Task AcilButon_KonumlaKaydedilir_HerAtanmisYakinaBildirimYazilir_PanelHaritaGosterir()
    {
        var hasan = await GirisliAsync("hasan@ornek.test");
        var yanit = await FormGonderAsync(hasan, "/Panelim", "/Panelim?handler=Acil", new()
        {
            ["enlem"] = "39.92077", ["boylam"] = "32.85411", ["dogruluk"] = "30",
        });
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Contains("Konumunuz da gönderildi", WebUtility.HtmlDecode(await hasan.GetStringAsync("/Panelim")));

        var (olay, bildirimSayisi, yakinSayisi) = _fabrika.Sorgula(c =>
        {
            var o = c.Olaylar.Single(x => x.Yasli.Ad == "Hasan" && x.Tur == OlayTuru.AcilButon && x.Durum == OlayDurumu.Acik);
            return (o, c.Bildirimler.Count(b => b.OlayId == o.Id), c.YasliBakicilar.Count(yb => yb.YasliId == o.YasliId));
        });
        Assert.Equal((39.92077, 32.85411, 30.0), (olay.Enlem, olay.Boylam, olay.KonumDogrulugu));   // nokta → ondalık, kültürden bağımsız
        Assert.Equal(yakinSayisi, bildirimSayisi);

        var panel = WebUtility.HtmlDecode(await (await GirisliAsync("murat@ornek.test")).GetStringAsync("/"));
        Assert.Contains("https://www.openstreetmap.org/?mlat=39.92077&mlon=32.85411", panel);
        Assert.Contains("Haritada aç", panel);
        Assert.Contains("bekliyor", panel);                         // bildirim durumu
    }

    [Fact]
    public async Task AcilButon_KonumGelmezseVeyaBozuksaYineAcilir()
    {
        var ayse = await GirisliAsync("ayse@ornek.test");
        await FormGonderAsync(ayse, "/Panelim", "/Panelim?handler=Acil", new() { ["enlem"] = "abc", ["boylam"] = "" });

        Assert.Contains("Konumunuz alınamadı", WebUtility.HtmlDecode(await ayse.GetStringAsync("/Panelim")));
        Assert.True(_fabrika.Sorgula(c => c.Olaylar.Any(o => o.Yasli.Ad == "Ayşe" && o.Tur == OlayTuru.AcilButon
            && o.Durum == OlayDurumu.Acik && o.Enlem == null)));
    }

    [Fact]
    public async Task BildirimAyari_KonuKaydedilir_TestBildirimiGider_GecersizKonuReddedilir()
    {
        var selin = await GirisliAsync("selin@ornek.test");

        await FormGonderAsync(selin, "/Hesap/Bildirim", "/Hesap/Bildirim?handler=Kaydet", new() { ["Konu"] = "kısa" });
        Assert.Null(_fabrika.Sorgula(c => c.Bakicilar.Single(b => b.Eposta == "selin@ornek.test").BildirimKonusu));

        Assert.Equal(HttpStatusCode.Redirect,
            (await FormGonderAsync(selin, "/Hesap/Bildirim", "/Hesap/Bildirim?handler=Kaydet", new() { ["Konu"] = "selin-sayfa-testi-9" })).StatusCode);
        Assert.Equal("selin-sayfa-testi-9", _fabrika.Sorgula(c => c.Bakicilar.Single(b => b.Eposta == "selin@ornek.test").BildirimKonusu));

        await FormGonderAsync(selin, "/Hesap/Bildirim", "/Hesap/Bildirim?handler=Test", new());
        Assert.Contains("Test bildirimi gönderildi", WebUtility.HtmlDecode(await selin.GetStringAsync("/Hesap/Bildirim")));
        Assert.Contains(_fabrika.Kanal.Gonderilenler, m => m.Konu == "selin-sayfa-testi-9");
    }

    [Theory]
    [InlineData("ayse@ornek.test")]
    [InlineData("yonetici@ornek.test")]
    public async Task BildirimAyari_YalnizcaBakiciyaAcik(string eposta)
    {
        var yanit = await (await GirisliAsync(eposta)).GetAsync("/Hesap/Bildirim");
        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString ?? "");
    }
}
