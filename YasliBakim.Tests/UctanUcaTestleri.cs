using YasliBakim.Entities.Concrete;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using YasliBakim.Business.Concrete;
using YasliBakim.DataAccess.Abstract;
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
    public async Task Hafta10_SessizlikKontroluOlayAcar_BakiciFiltreleyipTopluKapatir()
    {
        var hasanId = YasliId("Hasan");

        // 1) Arka plan kontrolü (SessizlikKontrolServisi'nin her turda yaptığı iş), örnek verinin 3 gün sonrasında sabah 10:00'da.
        //    Saat sabitlenir: sonuç testin çalıştığı saate (gece/gündüz) bağlı olmasın.
        using (var scope = _fabrika.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var anomali = new AnomaliManager(sp.GetRequiredService<IKullaniciRepository>(), sp.GetRequiredService<IAktiviteKaydiRepository>(),
                sp.GetRequiredService<IOlayRepository>(), new SabitSaat(DateTime.Today.AddDays(3).AddHours(10)));
            Assert.True(await anomali.SessizlikleriIsleAsync() > 0);
            Assert.Equal(0, await anomali.SessizlikleriIsleAsync());         // aynı sessizlik için ikinci olay yok
        }
        var hasanSessizlik = _fabrika.Sorgula(c => c.Olaylar.Single(o => o.YasliId == hasanId && o.Tur == OlayTuru.Sessizlik));
        Assert.Equal(OlaySeviyesi.Yuksek, hasanSessizlik.Seviye);

        // 2) Murat genel bakışta yalnızca sessizlik olaylarını filtreler; yalnızca kendi yaşlılarınınkini görür.
        var murat = await GirisliAsync("murat@ornek.test");
        var filtreli = await SayfaMetniAsync(murat, "/?FiltreTur=Sessizlik");
        Assert.Contains("saattir yaşlıdan haber yok", filtreli);
        Assert.DoesNotContain("Ayşe Örnekoğlu", filtreli);
        var muratinkiler = _fabrika.Sorgula(c => c.Olaylar
            .Where(o => o.Tur == OlayTuru.Sessizlik && o.Durum != OlayDurumu.Cozuldu
                        && o.Yasli.Bakicilar.Any(yb => yb.Bakici.Eposta == "murat@ornek.test"))
            .Select(o => o.Id).ToList());
        Assert.Contains(hasanSessizlik.Id, muratinkiler);

        // 3) Listedekilerin hepsini seçip tek seferde kapatır; aynı filtreye geri döner.
        var alanlar = muratinkiler.Select(id => new KeyValuePair<string, string>("olayIdler", id.ToString())).ToList();
        alanlar.Add(new("__RequestVerificationToken", await UygulamaFabrikasi.TokenAlAsync(murat, "/?FiltreTur=Sessizlik")));
        var yanit = await murat.PostAsync("/?handler=TopluCoz&FiltreTur=Sessizlik", new FormUrlEncodedContent(alanlar));
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);

        var sonra = await SayfaMetniAsync(murat, yanit.Headers.Location!.OriginalString);
        Assert.Contains($"{muratinkiler.Count} olay çözüldü", sonra);
        Assert.Contains("Filtreye uyan açık olay yok.", sonra);
        Assert.Equal(OlayDurumu.Cozuldu, _fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == hasanSessizlik.Id).Durum));
    }

    [Fact]
    public async Task Hafta10_YapayZekaAnaliziOruntuOlayiAcar_BakiciGerekceyiGorur()
    {
        var hasanId = YasliId("Hasan");
        // 1) Hasan'ın son iki haftası: önceki hafta iyi, son hafta ağrı ve ruh hali kötüleşmiş, hareket azalmış.
        _fabrika.Sorgula(c =>
        {
            var simdi = DateTime.Now;
            for (var g = 1; g <= 14; g++)
            {
                var zaman = simdi.AddDays(-g).AddHours(1);
                var kotu = g <= 7;
                c.AktiviteKayitlari.Add(new AktiviteKaydi { YasliId = hasanId, Tur = AktiviteTuru.GunlukDurum, KayitZamani = zaman,
                    RuhHali = kotu ? RuhHali.CokKotu : RuhHali.Iyi, AgriSeviyesi = kotu ? 8 : 1 });
                c.AktiviteKayitlari.Add(new AktiviteKaydi { YasliId = hasanId, Tur = AktiviteTuru.Aktivite, KayitZamani = zaman.AddMinutes(5),
                    Kategori = AktiviteKategorisi.Yuruyus, SureDakika = kotu ? 5 : 60 });
            }
            return c.SaveChanges();
        });

        // 2) Model (sahte) geçerli bir JSON kararı döner; gerçek API çağrılmaz.
        var yz = _fabrika.YapayZeka;
        yz.Etkin = true;
        yz.Yanit = _ => YasliBakim.Business.YapayZeka.YapayZekaYaniti.Tamam("""
            {"anomali_var":true,"duzey":"yuksek","gerekceler":[{"alan":"agri","aciklama":"Ağrı ortalaması 1'den 8'e çıktı."},
             {"alan":"aktivite","aciklama":"Yürüyüş haftalık 420 dakikadan 35 dakikaya düştü."}],"oneri":"Bugün arayıp ağrısını sorun; gerekirse doktora götürün."}
            """, "sahte-model");
        try
        {
            // 3) Murat analiz sayfasından "Şimdi analiz et" der.
            var murat = await GirisliAsync("murat@ornek.test");
            var yanit = await FormGonderAsync(murat, "/Analiz", $"/Analiz?handler=Analiz&yasliId={hasanId}", new());
            Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);

            // Modele kişisel veri gitmedi.
            var istem = yz.Istekler.Last();
            Assert.DoesNotContain("Hasan", istem.Sistem + istem.Kullanici);
            Assert.DoesNotContain("Alzheimer", istem.Kullanici);

            // 4) Sayfada sonuç, kaynak, gerekçe ve öneri görünür; genel bakışta örüntü olayı açılmıştır.
            var sayfa = await SayfaMetniAsync(murat, "/Analiz");
            Assert.Contains("Yapay zekâ + kural", sayfa);
            Assert.Contains("Ağrı ortalaması 1'den 8'e çıktı.", sayfa);
            Assert.Contains("Bugün arayıp ağrısını sorun", sayfa);

            var olay = _fabrika.Sorgula(c => c.Olaylar.Single(o => o.YasliId == hasanId && o.Tur == OlayTuru.AktiviteOruntusu));
            Assert.True(olay.Seviye >= OlaySeviyesi.Orta);
            Assert.Contains("Yapay zekâ + kural", await SayfaMetniAsync(murat, "/?FiltreTur=AktiviteOruntusu"));
        }
        finally
        {
            yz.Etkin = false;
        }
    }

    [Fact]
    public async Task Hafta11_AcilGorulmezseYukseltilir_PanelKartiVeRozetGosterir_GordumYukseltmeyiDurdurur()
    {
        var ayseId = YasliId("Ayşe");
        var elifId = BakiciId("elif@ornek.test");

        // 1) Ayşe acil butona basar.
        var ayse = await GirisliAsync("ayse@ornek.test");
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(ayse, "/Panelim", "/Panelim?handler=Acil", new())).StatusCode);
        var acil = _fabrika.Sorgula(c => c.Olaylar.Where(o => o.YasliId == ayseId && o.Tur == OlayTuru.AcilButon && o.Durum == OlayDurumu.Acik)
            .OrderByDescending(o => o.Id).First());
        Assert.True(acil.BildirimPlanlandi);

        // 2) Elif'in panelinde Ayşe'nin kartı "Acil", menü rozeti kırmızı.
        var elif = await GirisliAsync("elif@ornek.test");
        var panel = await SayfaMetniAsync(elif, "/");
        Assert.Contains("aria-label=\"Ayşe Örnekoğlu: Acil\"", panel);
        Assert.Contains("text-bg-danger", panel);

        // 3) 6 dakika sonra kimse "Gördüm" dememiş: arka plan turu (BildirimGondericiServisi'nin işi) tüm yakınlara tekrar bildirimi planlar.
        BildirimManager Bildirim(DateTime an, IServiceProvider sp) => new(sp.GetRequiredService<IBildirimRepository>(),
            sp.GetRequiredService<IBakiciRepository>(), sp.GetRequiredService<IOlayRepository>(), _fabrika.Kanal, _fabrika.Konum,
            new SabitSaat(an), Microsoft.Extensions.Logging.Abstractions.NullLogger<BildirimManager>.Instance);
        using (var scope = _fabrika.Services.CreateScope())
            Assert.True(await Bildirim(DateTime.Now.AddMinutes(6), scope.ServiceProvider).AcilYukseltmeleriIsleAsync() >= 1);
        var yakinSayisi = _fabrika.Sorgula(c => c.YasliBakicilar.Count(yb => yb.YasliId == ayseId));
        Assert.Equal(yakinSayisi, _fabrika.Sorgula(c => c.Bildirimler.Count(b => b.OlayId == acil.Id && b.YukseltmeMi)));

        // 4) Elif "Gördüm" der; daha sonraki turlar bu olayı bir daha yükseltmez.
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(elif, "/", "/?handler=Goruldu", new() { ["olayId"] = acil.Id.ToString() })).StatusCode);
        using (var scope = _fabrika.Services.CreateScope())
            await Bildirim(DateTime.Now.AddMinutes(30), scope.ServiceProvider).AcilYukseltmeleriIsleAsync();
        Assert.Equal(yakinSayisi, _fabrika.Sorgula(c => c.Bildirimler.Count(b => b.OlayId == acil.Id && b.YukseltmeMi)));
        Assert.Equal((OlayDurumu.Goruldu, (int?)elifId), _fabrika.Sorgula(c => c.Olaylar.Where(o => o.Id == acil.Id).Select(o => new { o.Durum, o.IlgilenenBakiciId }).AsEnumerable().Select(o => (o.Durum, o.IlgilenenBakiciId)).Single()));
    }

    [Fact]
    public async Task Hafta12_AcilBildirimiGecmisteGorunur_RaporTepkiSuresiniVeGrafikleriGosterir_CsvIndirilir()
    {
        var ayseId = YasliId("Ayşe");

        // 0) Elif telefonunun bildirim konusunu tanımlar (örnek veride tanımlı değil).
        var elif = await GirisliAsync("elif@ornek.test");
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(elif, "/Hesap/Bildirim", "/Hesap/Bildirim?handler=Kaydet",
            new() { ["Konu"] = "elif-uctan-uca-12" })).StatusCode);

        // 1) Ayşe acil butona basar; arka plan turu bildirimleri gönderir (sahte ntfy).
        var ayse = await GirisliAsync("ayse@ornek.test");
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(ayse, "/Panelim", "/Panelim?handler=Acil", new())).StatusCode);
        var acilId = _fabrika.Sorgula(c => c.Olaylar.Where(o => o.YasliId == ayseId && o.Tur == OlayTuru.AcilButon).Max(o => o.Id));
        using (var scope = _fabrika.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<YasliBakim.Business.Abstract.IBildirimService>().BekleyenleriGonderAsync();

        // 2) Elif "Gördüm" der: ilk tepki zamanı yazılır.
        Assert.Equal(HttpStatusCode.Redirect, (await FormGonderAsync(elif, "/", "/?handler=Goruldu", new() { ["olayId"] = acilId.ToString() })).StatusCode);
        Assert.NotNull(_fabrika.Sorgula(c => c.Olaylar.Single(o => o.Id == acilId).GorulmeZamani));

        // 3) Bildirim geçmişinde bu olayın bildirimleri "Gönderildi" olarak görünür; CSV'de de var.
        var gecmis = await SayfaMetniAsync(elif, $"/Bildirimler?YasliId={ayseId}&Durum=Gonderildi");
        Assert.Contains("Acil buton", gecmis);
        Assert.Contains("Gönderildi", gecmis);
        Assert.Contains("Acil buton;Kritik;", await elif.GetStringAsync($"/Bildirimler?handler=Csv&YasliId={ayseId}"));

        // 4) Bakım raporu: olay sayısı ve ortanca tepki süresi hesaplanmış, grafikler ve veri sınırları görünür.
        var rapor = await SayfaMetniAsync(elif, $"/Rapor?YasliId={ayseId}&Gun=7");
        Assert.Contains("Ortanca tepki süresi", rapor);
        Assert.DoesNotMatch(@"Ortanca tepki süresi</div>\s*<div class=""fs-2 fw-semibold"">—", rapor);
        Assert.Contains("<svg class=\"grafik\"", rapor);
        Assert.Contains("Verinin sınırları", rapor);
        var csv = await elif.GetStringAsync($"/Rapor?handler=Csv&YasliId={ayseId}&Gun=7");
        Assert.Matches(@"Olay sayısı;[1-9]\d*;", csv);
    }

    [Fact]
    public async Task SurumSayfaAltindaGorunur()
    {
        var html = await _fabrika.IstemciOlustur().GetStringAsync("/Hesap/Giris");
        Assert.Matches(@"Sürüm \d+\.\d+\.\d+", WebUtility.HtmlDecode(html));
    }
}
