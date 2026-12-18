using System.Net;
using Microsoft.Extensions.DependencyInjection;
using YasliBakim.Business.Abstract;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

/// <summary>
/// Hafta 15 – final entegrasyon. İki soru:
/// 1) Her rol, her sayfada doğru sonucu alıyor mu? (yetki matrisi: modüller tek tek değil, birlikte)
/// 2) Hafta 9–14'te eklenen özellikler tek bir akışta birbirini besliyor mu? (final senaryosu)
/// </summary>
public class FinalEntegrasyonTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public FinalEntegrasyonTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private int YasliId(string ad) => _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == ad).Id);

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Redirect, (await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola)).StatusCode);
        return istemci;
    }

    private static async Task<HttpResponseMessage> FormGonderAsync(HttpClient istemci, string sayfa, string adres,
        Dictionary<string, string> alanlar)
    {
        alanlar["__RequestVerificationToken"] = await UygulamaFabrikasi.TokenAlAsync(istemci, sayfa);
        return await istemci.PostAsync(adres, new FormUrlEncodedContent(alanlar));
    }

    // Beklenen sonuç: A = açılır (200), E = erişim engellendi sayfasına yönlendirme.
    // {F} Fatma (Selin'e atanmış), {M} Mehmet (Selin'e atanmamış) ile değiştirilir.
    public static TheoryData<string, string, string, string> Matris => new()
    {
        //  adres                                   yönetici  bakıcı(selin)  yaşlı(ayşe)
        { "/",                                         "A", "A", "E" },
        { "/Panelim",                                  "E", "E", "A" },
        { "/Aktiviteler/Yeni?yasliId={F}",             "E", "A", "A" },
        { "/Aktiviteler/Gecmis?yasliId={F}",           "A", "A", "A" },   // yaşlı için parametre yok sayılır, kendi geçmişi açılır
        { "/Hatirlatmalar/Duzenle?yasliId={F}",        "A", "A", "E" },
        { "/Yaslilar/Detay/{F}",                       "A", "A", "E" },
        { "/Analiz",                                   "A", "A", "E" },
        { "/Rapor?YasliId={F}",                        "A", "A", "E" },
        { "/Bildirimler",                              "A", "A", "E" },
        { "/Hesap/Bildirim",                           "E", "A", "E" },
        { "/Yonetim/Kullanicilar",                     "A", "E", "E" },
        // Sahiplik: bakıcı atanmadığı yaşlıyı göremez, yönetici görür.
        { "/Yaslilar/Detay/{M}",                       "A", "E", "E" },
        { "/Rapor?YasliId={M}",                        "A", "E", "E" },
        { "/Aktiviteler/Gecmis?yasliId={M}",           "A", "E", "A" },
        { "/Hatirlatmalar/Duzenle?yasliId={M}",        "A", "E", "E" },
        // Herkese açık
        { "/Privacy",                                  "A", "A", "A" },
        { "/saglik",                                   "A", "A", "A" },
    };

    [Theory]
    [MemberData(nameof(Matris))]
    public async Task YetkiMatrisi_HerRolHerSayfadaBeklenenSonucuAlir(string sablon, string yonetici, string bakici, string yasli)
    {
        var adres = sablon.Replace("{F}", YasliId("Fatma").ToString()).Replace("{M}", YasliId("Mehmet").ToString());

        foreach (var (eposta, beklenen) in new[] { ("yonetici@ornek.test", yonetici), ("selin@ornek.test", bakici), ("ayse@ornek.test", yasli) })
        {
            var yanit = await (await GirisliAsync(eposta)).GetAsync(adres);
            var gercek = yanit.StatusCode == HttpStatusCode.OK ? "A"
                : yanit.StatusCode == HttpStatusCode.Redirect && yanit.Headers.Location?.OriginalString.Contains("/Hesap/ErisimEngellendi") == true ? "E"
                : $"{(int)yanit.StatusCode} {yanit.Headers.Location}";
            Assert.True(beklenen == gercek, $"{eposta} → {adres}: beklenen {beklenen}, gelen {gercek}");
        }
    }

    [Theory]
    [MemberData(nameof(Matris))]
    public async Task GirisYapmamisKullanici_YalnizcaHerkeseAcikSayfalariGorur(string sablon, string _, string __, string ___)
    {
        var adres = sablon.Replace("{F}", "1").Replace("{M}", "2");
        var yanit = await _fabrika.IstemciOlustur().GetAsync(adres);

        if (adres is "/Privacy" or "/saglik")
            Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        else
            Assert.StartsWith("/Hesap/Giris", yanit.Headers.Location?.PathAndQuery);
    }

    [Fact]
    public async Task FinalSenaryosu_AcilButondanRaporaKadarTumModuller()
    {
        var ayseId = YasliId("Ayşe");
        var kanal = _fabrika.Kanal;

        // 1) Hafta 11 – Selin bildirim konusunu tanımlar (örnek veride yok).
        var selin = await GirisliAsync("selin@ornek.test");
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(selin, "/Hesap/Bildirim", "/Hesap/Bildirim?handler=Kaydet",
            new() { ["Konu"] = "selin-final-15" })).StatusCode);

        // 2) Hafta 7 – Ayşe kendini kötü hisseder → anomali olayı.
        var ayse = await GirisliAsync("ayse@ornek.test");
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(ayse, "/Panelim", "/Panelim?handler=Durum",
            new() { ["ruhHali"] = nameof(RuhHali.CokKotu), ["agri"] = "8" })).StatusCode);

        // 3) Hafta 9 – acil buton, tarayıcı konumuyla.
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(ayse, "/Panelim", "/Panelim?handler=Acil",
            new() { ["enlem"] = "39.92077", ["boylam"] = "32.85411", ["dogruluk"] = "15" })).StatusCode);
        var acil = _fabrika.Sorgula(c => c.Olaylar.Where(o => o.YasliId == ayseId && o.Tur == OlayTuru.AcilButon).OrderBy(o => o.Id).Last());
        Assert.Equal((OlaySeviyesi.Kritik, true), (acil.Seviye, acil.Enlem is not null));

        // 4) Hafta 9 – arka plan turu: adres çözülür (sahte Nominatim), Selin'in telefonuna bildirim gider (sahte ntfy).
        //    Elif'in konusu olmadığı için onun bildirimi atlanır; hata değildir.
        using (var scope = _fabrika.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<IBildirimService>().BekleyenleriGonderAsync();
        var mesaj = Assert.Single(kanal.Gonderilenler, m => m.Konu == "selin-final-15" && m.Baslik.Contains("ACİL"));
        Assert.Contains("Ayşe", mesaj.Baslik);
        Assert.Contains(_fabrika.Konum.Adres!, mesaj.Metin);
        Assert.Equal(BildirimDurumu.Atlandi, _fabrika.Sorgula(c =>
            c.Bildirimler.Single(b => b.OlayId == acil.Id && b.Bakici.Eposta == "elif@ornek.test").Durum));

        // 5) Hafta 11 – Selin panelde açık olayı görür ve "Gördüm" der; ilk tepki zamanı yazılır.
        var panel = WebUtility.HtmlDecode(await selin.GetStringAsync("/"));
        Assert.Contains("Acil buton", panel);
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(selin, "/", "/?handler=Goruldu",
            new() { ["olayId"] = acil.Id.ToString() })).StatusCode);
        Assert.NotNull(_fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == acil.Id).GorulmeZamani));

        // 6) Hafta 10 – Selin aktivite analizini başlatır (yapay zekâ kapalı → kural tabanlı sonuç kaydedilir).
        var analizOnce = _fabrika.Sorgula(c => c.AktiviteAnalizleri.Count(a => a.YasliId == ayseId));
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(selin, "/Analiz", $"/Analiz?handler=Analiz&yasliId={ayseId}", new())).StatusCode);
        Assert.Equal(analizOnce + 1, _fabrika.Sorgula(c => c.AktiviteAnalizleri.Count(a => a.YasliId == ayseId)));

        // 7) Hafta 14 – iş kuralı ihlali kullanıcıya Türkçe mesajla, aynı sayfada gösterilir (500 değil).
        var gelecek = DateTime.Now.AddDays(1).ToString("yyyy-MM-ddTHH:mm");
        var hatali = await FormGonderAsync(selin, $"/Aktiviteler/Yeni?yasliId={ayseId}", $"/Aktiviteler/Yeni?yasliId={ayseId}", new()
        {
            ["Form.Kategori"] = nameof(AktiviteKategorisi.Yuruyus), ["Form.SureDakika"] = "30", ["Form.Zaman"] = gelecek,
        });
        Assert.Equal(HttpStatusCode.OK, hatali.StatusCode);
        Assert.Contains("Henüz yapılmamış bir aktivite kaydedilemez.", WebUtility.HtmlDecode(await hatali.Content.ReadAsStringAsync()));

        // 8) Hafta 12 – bakım raporunda tepki süresi ve grafikler; bildirim geçmişi CSV'sinde acil bildirim.
        var rapor = WebUtility.HtmlDecode(await selin.GetStringAsync($"/Rapor?YasliId={ayseId}&Gun=7"));
        Assert.Contains("Ortanca tepki süresi", rapor);
        Assert.Contains("<svg class=\"grafik\"", rapor);
        Assert.Contains("Acil buton;Kritik;", await selin.GetStringAsync($"/Bildirimler?handler=Csv&YasliId={ayseId}"));

        // 9) Olay çözülür; açık olay listesinden çıkar.
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(selin, "/", "/?handler=Cozuldu",
            new() { ["olayId"] = acil.Id.ToString() })).StatusCode);
        Assert.Equal(OlayDurumu.Cozuldu, _fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == acil.Id).Durum));

        // 10) Hafta 14 – sağlık kontrolü ve sürüm.
        Assert.Equal("Healthy", await _fabrika.IstemciOlustur().GetStringAsync("/saglik"));
        Assert.Matches(@"Sürüm \d+\.\d+\.\d+", WebUtility.HtmlDecode(await selin.GetStringAsync("/Privacy")));
    }
}
