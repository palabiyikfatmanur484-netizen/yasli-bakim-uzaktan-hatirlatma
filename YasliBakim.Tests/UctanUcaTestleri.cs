using System.Net;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

/// <summary>
/// Hafta 8 ara sürüm: modüllerin birlikte çalıştığını gerçek HTTP istekleriyle, demo senaryosundaki sırayla doğrular.
/// Kullanıcı (giriş + rol) → Hatırlatma → Günlük durum → Acil buton → Olay → Yakın paneli zinciri tek akışta test edilir.
/// Tek tek modül testleri ayrı sınıflarda; burada önemli olan bir modülün çıktısının diğerinin girdisi olmasıdır.
/// </summary>
public class UctanUcaTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public UctanUcaTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private int YasliId(string ad) => _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == ad).Id);
    private int BakiciId(string eposta) => _fabrika.Sorgula(c => c.Bakicilar.Single(b => b.Eposta == eposta).Id);

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        var yanit = await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola);
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);     // giriş başarılı → yönlendirme
        return istemci;
    }

    private static async Task<string> SayfaMetniAsync(HttpClient istemci, string adres) =>
        WebUtility.HtmlDecode(await istemci.GetStringAsync(adres));

    private static async Task<HttpResponseMessage> FormGonderAsync(HttpClient istemci, string sayfa, string adres,
        Dictionary<string, string> alanlar)
    {
        alanlar["__RequestVerificationToken"] = await UygulamaFabrikasi.TokenAlAsync(istemci, sayfa);
        return await istemci.PostAsync(adres, new FormUrlEncodedContent(alanlar));
    }

    private static void Engellendi(HttpResponseMessage yanit) =>
        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString ?? "");

    [Fact]
    public async Task DemoSenaryosu_HatirlatmadanOlayaVeCozumeKadar()
    {
        var hasanId = YasliId("Hasan");
        var muratId = BakiciId("murat@ornek.test");
        var simdi = DateTime.Now;
        var saat = new TimeOnly(simdi.Hour, simdi.Minute);

        // 1) Bakıcı (Murat, Hasan'ın birincil sorumlusu) yeni bir ilaç hatırlatması ekler.
        var murat = await GirisliAsync("murat@ornek.test");
        var duzenle = $"/Hatirlatmalar/Duzenle?yasliId={hasanId}";
        var ekle = await FormGonderAsync(murat, duzenle, duzenle, new()
        {
            ["Form.Baslik"] = "Uçtan uca ilaç", ["Form.Tur"] = nameof(HatirlatmaTuru.Ilac), ["Form.Saat"] = saat.ToString("HH:mm"),
            ["Form.Tekrar"] = nameof(TekrarTipi.Gunluk), ["Form.BaslangicTarihi"] = simdi.ToString("yyyy-MM-dd"),
        });
        Assert.Equal(HttpStatusCode.Redirect, ekle.StatusCode);
        var h = _fabrika.Sorgula(c => c.Hatirlatmalar.Single(x => x.Baslik == "Uçtan uca ilaç"));
        Assert.Equal((hasanId, muratId), (h.YasliId, h.OlusturanBakiciId));

        // 2) Yaşlı (Hasan) giriş yapar; hatırlatma panelinde "bugün" listesinde görünür.
        var hasan = await GirisliAsync("hasan@ornek.test");
        Assert.Contains("Uçtan uca ilaç", await SayfaMetniAsync(hasan, "/Panelim"));

        // 3) Hasan ilacı "Atla" der → onay kaydı (Atlandı) + ilaç olduğu için yakınlara olay.
        var planlanan = DateOnly.FromDateTime(simdi).ToDateTime(saat);
        var atla = await FormGonderAsync(hasan, "/Panelim", "/Panelim?handler=Yanit", new()
        {
            ["hatirlatmaId"] = h.Id.ToString(), ["planlanan"] = planlanan.ToString("yyyy-MM-ddTHH:mm:ss"), ["alindi"] = "false",
        });
        Assert.Equal(HttpStatusCode.Redirect, atla.StatusCode);
        var onay = _fabrika.Sorgula(c => c.AktiviteKayitlari.Single(a => a.HatirlatmaId == h.Id));
        Assert.Equal(AktiviteDurumu.Atlandi, onay.Durum);
        var ilacOlayi = _fabrika.Sorgula(c => c.Olaylar.Single(o => o.AktiviteKaydiId == onay.Id));
        Assert.Equal(OlayTuru.KacirilanHatirlatma, ilacOlayi.Tur);

        // 4) Hasan kendini çok kötü hissettiğini bildirir → günlük durum + anomali olayı.
        var durum = await FormGonderAsync(hasan, "/Panelim", "/Panelim?handler=Durum", new()
        {
            ["ruhHali"] = nameof(RuhHali.CokKotu), ["agri"] = "9", ["not"] = "Başım dönüyor",
        });
        Assert.Equal(HttpStatusCode.Redirect, durum.StatusCode);
        var bugun = DateTime.Today;
        var anomali = _fabrika.Sorgula(c => c.Olaylar.Single(o => o.YasliId == hasanId && o.Tur == OlayTuru.Anomali
            && o.OlusmaZamani >= bugun));
        Assert.Equal(OlaySeviyesi.Yuksek, anomali.Seviye);

        // 5) Hasan acil butona iki kez basar → yalnızca bir kritik olay (çift basma alarm çoğaltmaz).
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(hasan, "/Panelim", "/Panelim?handler=Acil", new())).StatusCode);
        var acil = _fabrika.Sorgula(c => c.Olaylar.Single(o => o.YasliId == hasanId && o.Tur == OlayTuru.AcilButon
            && o.Durum != OlayDurumu.Cozuldu));
        Assert.Equal(OlaySeviyesi.Kritik, acil.Seviye);

        // 6) Murat genel bakışta üç olayı da Türkçe adlarıyla görür, en üstte kritik olan.
        var panel = await SayfaMetniAsync(murat, "/");
        Assert.Contains("'Uçtan uca ilaç'", panel);
        Assert.Contains("Acil buton", panel);
        Assert.Contains("Kaçırılan hatırlatma", panel);
        Assert.DoesNotContain(">KacirilanHatirlatma<", panel);
        Assert.True(panel.IndexOf("Acil buton", StringComparison.Ordinal) < panel.IndexOf("'Uçtan uca ilaç'", StringComparison.Ordinal));

        // 7) Murat acil olayı "gördüm" der, sonra üçünü de çözer → açık olay listesinden çıkar.
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(murat, "/", "/?handler=Goruldu", new() { ["olayId"] = acil.Id.ToString() })).StatusCode);
        var gorulen = _fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == acil.Id));
        Assert.Equal((OlayDurumu.Goruldu, muratId), (gorulen.Durum, gorulen.IlgilenenBakiciId));

        foreach (var olayId in new[] { acil.Id, anomali.Id, ilacOlayi.Id })
            Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(murat, "/", "/?handler=Cozuldu", new() { ["olayId"] = olayId.ToString() })).StatusCode);

        Assert.True(_fabrika.Sorgula(c => c.Olaylar.Where(o => new[] { acil.Id, anomali.Id, ilacOlayi.Id }.Contains(o.Id))
            .All(o => o.Durum == OlayDurumu.Cozuldu && o.CozulmeZamani != null && o.IlgilenenBakiciId == muratId)));
        Assert.DoesNotContain("'Uçtan uca ilaç'", await SayfaMetniAsync(murat, "/"));

        // 8) Bakıcının yaşlı detayı ve geçmiş ekranı aynı veriyi gösterir (hatırlatma + durum + uyum).
        var detay = await SayfaMetniAsync(murat, $"/Yaslilar/Detay/{hasanId}");
        Assert.Contains("Uçtan uca ilaç", detay);
        Assert.Contains("Başım dönüyor", detay);
        var gecmis = await SayfaMetniAsync(hasan, "/Aktiviteler/Gecmis");
        Assert.Contains("Uçtan uca ilaç", gecmis);
        Assert.Contains("Başım dönüyor", gecmis);
    }

    [Fact]
    public async Task Olay_YalnizcaAtanmisBakiciIsaretler_YoneticiVeYabanciBakiciIsaretleyemez()
    {
        var ayseId = YasliId("Ayşe");
        var ayse = await GirisliAsync("ayse@ornek.test");
        await FormGonderAsync(ayse, "/Panelim", "/Panelim?handler=Acil", new());
        var olayId = _fabrika.Sorgula(c => c.Olaylar.Single(o => o.YasliId == ayseId && o.Tur == OlayTuru.AcilButon
            && o.Durum == OlayDurumu.Acik).Id);

        // Murat Ayşe'ye atanmamış: olayı listesinde görmez, adres/form üzerinden de çözemez (IDOR).
        var murat = await GirisliAsync("murat@ornek.test");
        Assert.DoesNotContain("Ayşe Örnekoğlu", await SayfaMetniAsync(murat, "/"));
        Assert.Contains("Ayşe Örnekoğlu", await SayfaMetniAsync(await GirisliAsync("selin@ornek.test"), "/"));   // kontrolün anlamlı olduğunu gösterir
        Engellendi(await FormGonderAsync(murat, "/", "/?handler=Cozuldu", new() { ["olayId"] = olayId.ToString() }));

        // Yönetici olayı görür ama işaretleme butonu yoktur; form gönderse de reddedilir.
        var yonetici = await GirisliAsync("yonetici@ornek.test");
        var yoneticiPaneli = await SayfaMetniAsync(yonetici, "/");
        Assert.Contains("Acil buton", yoneticiPaneli);
        Assert.DoesNotContain("handler=Cozuldu", yoneticiPaneli);
        Engellendi(await FormGonderAsync(yonetici, "/", "/?handler=Cozuldu", new() { ["olayId"] = olayId.ToString() }));

        // Yaşlı, yakın paneline hiç giremez.
        Engellendi(await ayse.GetAsync("/"));

        Assert.Equal(OlayDurumu.Acik, _fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == olayId).Durum));

        // Ayşe'nin kızı Elif (atanmış) çözer.
        var elif = await GirisliAsync("elif@ornek.test");
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(elif, "/", "/?handler=Cozuldu", new() { ["olayId"] = olayId.ToString() })).StatusCode);
        Assert.Equal(OlayDurumu.Cozuldu, _fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == olayId).Durum));

        // Çözülmüş olay ikinci kez çözülmez; hata mesajı gösterilir, sayfa çökmez.
        var tekrar = await FormGonderAsync(elif, "/", "/?handler=Cozuldu", new() { ["olayId"] = olayId.ToString() });
        Assert.Equal(HttpStatusCode.Redirect, tekrar.StatusCode);
        Assert.Contains("zaten çözüldü", await SayfaMetniAsync(elif, "/"));
    }

    [Fact]
    public async Task SurumSayfaAltindaGorunur()
    {
        var html = await _fabrika.IstemciOlustur().GetStringAsync("/Hesap/Giris");
        Assert.Matches(@"Sürüm \d+\.\d+\.\d+", WebUtility.HtmlDecode(html));
    }
}
