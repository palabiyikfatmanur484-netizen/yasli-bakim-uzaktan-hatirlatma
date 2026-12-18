using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using YasliBakim.DataAccess.Seed;

namespace YasliBakim.Tests;

/// <summary>
/// Hafta 14 – dağıtım hazırlığı: sağlık kontrolü, Türkçe durum sayfaları, sunucu dilinden bağımsız biçimlendirme
/// ve canlı ortam ayarının eksik bağlantı dizesini sessizce geçmemesi.
/// </summary>
public class DagitimTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public DagitimTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    [Fact]
    public async Task Saglik_GirisGerektirmez_AyrintiVermez()
    {
        var yanit = await _fabrika.IstemciOlustur().GetAsync("/saglik");

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal("Healthy", await yanit.Content.ReadAsStringAsync());   // bağlantı dizesi, sürüm vb. dışarı verilmez
    }

    [Fact]
    public async Task OlmayanSayfa_GirissizKullaniciGiriseYonlendirilir()
    {
        // Varsayılan "giriş zorunlu" kuralı eşleşmeyen adreslere de uygulanır: dışarıdan hangi adreslerin var olduğu anlaşılmaz.
        var yanit = await _fabrika.IstemciOlustur().GetAsync("/boyle-bir-sayfa-yok");

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.StartsWith("/Hesap/Giris", yanit.Headers.Location?.PathAndQuery);
    }

    [Theory]
    [InlineData("/boyle-bir-sayfa-yok")]
    [InlineData("/Yaslilar/Detay/999999")]
    public async Task OlmayanSayfaVeKayit_GirisliKullaniciyaTurkce404_KodKorunur(string adres)
    {
        var yonetici = _fabrika.IstemciOlustur();
        await _fabrika.GirisYapAsync(yonetici, "yonetici@ornek.test", OrnekVeri.DemoParola);

        var yanit = await yonetici.GetAsync(adres);

        Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
        Assert.Contains("Sayfa bulunamadı", WebUtility.HtmlDecode(await yanit.Content.ReadAsStringAsync()));
    }


    [Fact]
    public void CanliOrtam_BaglantiDizesiYoksa_AnlasilirMesajlaDurur()
    {
        using var fabrika = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Production"));

        var hata = Assert.Throws<InvalidOperationException>(() => fabrika.CreateClient());

        Assert.Contains("ConnectionStrings__DefaultConnection", hata.Message);
    }
}

/// <summary>
/// Sunucunun varsayılan dili süreç geneli bir ayardır; diğer testleri etkilememesi için bu sınıf tek başına (paralel olmadan) çalışır.
/// </summary>
[CollectionDefinition(nameof(SunucuDiliKoleksiyonu), DisableParallelization = true)]
public class SunucuDiliKoleksiyonu;

[Collection(nameof(SunucuDiliKoleksiyonu))]
public class SunucuDiliTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public SunucuDiliTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    [Fact]
    public async Task SunucuDiliIngilizceOlsaBile_GunAdlariTurkce()
    {
        var selin = _fabrika.IstemciOlustur();
        await _fabrika.GirisYapAsync(selin, "selin@ornek.test", OrnekVeri.DemoParola);
        var fatmaId = _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == "Fatma").Id);
        selin.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US");

        // Konteyner / İngilizce sunucu: istek iş parçacıklarının varsayılan dili en-US.
        var onceki = (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture);
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        string sayfa;
        try
        {
            // 14–20 Aralık 2026: pazartesiden pazara bir hafta
            sayfa = WebUtility.HtmlDecode(await selin.GetStringAsync(
                $"/Aktiviteler/Gecmis?yasliId={fatmaId}&Baslangic=2026-12-14&Bitis=2026-12-20"));
        }
        finally
        {
            (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture) = onceki;
        }

        Assert.Contains("14.12 Pzt", sayfa);
        Assert.Contains("20.12 Paz", sayfa);
        Assert.DoesNotContain("14.12 Mon", sayfa);
    }
}
