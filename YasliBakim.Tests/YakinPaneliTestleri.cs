using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using YasliBakim.Business.Concrete;
using YasliBakim.Business.Kurallar;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

// Hafta 11: yakın paneli ve acil durum modülü — bildirim tercihi, olay bildirimlerinin planlanması,
// acil durum yükseltmesi (5 dk görülmezse tekrar), durum kartları ve rozet.
public class YakinPaneliTestleri : IDisposable
{
    private readonly TestVeritabani _db = new();
    private static readonly DateTime Simdi = DateTime.Today.AddHours(14);
    private readonly SabitSaat _saat = new(Simdi);
    private readonly SahteBildirimKanali _kanal = new();
    private readonly OlayManager _olay;
    private readonly BildirimManager _bildirim;
    private readonly YakinPaneliManager _panel;
    private readonly Yasli _yasli;
    private readonly Yasli _digerYasli;
    private readonly Bakici _hassas;      // Düşük ve üstü her şeyi ister
    private readonly Bakici _varsayilan;  // Yüksek ve üstü (varsayılan)
    private readonly Bakici _baskasi;     // yalnızca diğer yaşlıya atanmış

    public YakinPaneliTestleri()
    {
        var c = _db.Context;
        _olay = new OlayManager(new EfOlayRepository(c), new EfGenericRepository<YasliBakici>(c), _saat);
        _bildirim = new BildirimManager(new EfBildirimRepository(c), new EfBakiciRepository(c), new EfOlayRepository(c), _kanal,
            new SahteKonumServisi(), _saat, NullLogger<BildirimManager>.Instance);
        _panel = new YakinPaneliManager(new EfYasliRepository(c), new EfGenericRepository<YasliBakici>(c), new EfOlayRepository(c),
            new EfAktiviteKaydiRepository(c), new EfAktiviteAnaliziRepository(c), _saat);

        _yasli = new Yasli { Ad = "Ayşe", Soyad = "Test", DogumTarihi = new DateOnly(1945, 1, 1) };
        _digerYasli = new Yasli { Ad = "Zeki", Soyad = "Başka", DogumTarihi = new DateOnly(1940, 1, 1) };
        _hassas = new Bakici { Ad = "Elif", Soyad = "H", Eposta = "h@ornek.test", Telefon = "0", Rol = BakiciRolu.AileYakini,
            BildirimKonusu = "yakin-hassas-12345", EnAzBildirimSeviyesi = OlaySeviyesi.Dusuk };
        _varsayilan = new Bakici { Ad = "Selin", Soyad = "V", Eposta = "v@ornek.test", Telefon = "0", Rol = BakiciRolu.ProfesyonelBakici,
            BildirimKonusu = "yakin-varsayilan-1" };
        _baskasi = new Bakici { Ad = "Can", Soyad = "B", Eposta = "c@ornek.test", Telefon = "0", Rol = BakiciRolu.AileYakini,
            BildirimKonusu = "yakin-baskasi-123" };
        c.AddRange(_yasli, _digerYasli, _hassas, _varsayilan, _baskasi,
            new YasliBakici { Yasli = _yasli, Bakici = _hassas },
            new YasliBakici { Yasli = _yasli, Bakici = _varsayilan },
            new YasliBakici { Yasli = _digerYasli, Bakici = _baskasi });
        c.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private Olay OlayEkle(OlayTuru tur, OlaySeviyesi seviye, Yasli? yasli = null, OlayDurumu durum = OlayDurumu.Acik)
    {
        var olay = new Olay { Yasli = yasli ?? _yasli, Tur = tur, Seviye = seviye, Aciklama = "test", OlusmaZamani = _saat.GetLocalNow().DateTime,
            Durum = durum, CozulmeZamani = durum == OlayDurumu.Cozuldu ? _saat.GetLocalNow().DateTime : null };
        _db.Context.Olaylar.Add(olay);
        _db.Context.SaveChanges();
        return olay;
    }

    private List<Bildirim> Bildirimler(int olayId) => _db.Context.Bildirimler.Where(b => b.OlayId == olayId).OrderBy(b => b.Id).ToList();

    // ---------- Kurallar ----------

    [Theory]
    [InlineData(OlayTuru.AcilButon, OlaySeviyesi.Kritik, OlaySeviyesi.Kritik, true)]
    [InlineData(OlayTuru.AcilButon, OlaySeviyesi.Dusuk, OlaySeviyesi.Kritik, true)]          // acil her zaman, tercihten bağımsız
    [InlineData(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Orta, OlaySeviyesi.Yuksek, false)]
    [InlineData(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Yuksek, OlaySeviyesi.Yuksek, true)]
    [InlineData(OlayTuru.Anomali, OlaySeviyesi.Dusuk, OlaySeviyesi.Dusuk, true)]
    [InlineData(OlayTuru.Sessizlik, OlaySeviyesi.Yuksek, OlaySeviyesi.Kritik, false)]
    public void BildirimGerekirMi_TercihVeAcilKurali(OlayTuru tur, OlaySeviyesi seviye, OlaySeviyesi tercih, bool beklenen) =>
        Assert.Equal(beklenen, BildirimKurallari.BildirimGerekirMi(
            new Olay { Tur = tur, Seviye = seviye }, new Bakici { EnAzBildirimSeviyesi = tercih }));

    [Theory]
    [InlineData(OlayTuru.AcilButon, OlayDurumu.Acik, 299, false, false)]   // 4 dk 59 sn
    [InlineData(OlayTuru.AcilButon, OlayDurumu.Acik, 300, false, true)]    // tam 5 dk
    [InlineData(OlayTuru.AcilButon, OlayDurumu.Goruldu, 600, false, false)] // biri gördü
    [InlineData(OlayTuru.AcilButon, OlayDurumu.Acik, 600, true, false)]    // zaten yükseltildi
    [InlineData(OlayTuru.Sessizlik, OlayDurumu.Acik, 600, false, false)]   // yalnızca acil
    public void YukseltmeGerekirMi_SinirDurumlari(OlayTuru tur, OlayDurumu durum, int saniye, bool yukseltilmis, bool beklenen)
    {
        var olay = new Olay { Tur = tur, Durum = durum, OlusmaZamani = Simdi, YukseltmeZamani = yukseltilmis ? Simdi : null };
        Assert.Equal(beklenen, BildirimKurallari.YukseltmeGerekirMi(olay, Simdi.AddSeconds(saniye)));
    }

    [Fact]
    public void YukseltmeMesaji_TekrarBasligiVeAciklamaTasir()
    {
        var olay = new Olay { Yasli = _yasli, Tur = OlayTuru.AcilButon, Seviye = OlaySeviyesi.Kritik, OlusmaZamani = Simdi };

        var normal = BildirimKurallari.MesajOlustur(olay, "konu-12345678");
        var tekrar = BildirimKurallari.MesajOlustur(olay, "konu-12345678", yukseltme: true);

        Assert.Equal("ACİL: Ayşe Test", normal.Baslik);
        Assert.Equal("TEKRAR – ACİL: Ayşe Test", tekrar.Baslik);
        Assert.StartsWith("5 dakikadır kimse \"Gördüm\" demedi.", tekrar.Metin);
        Assert.Equal(5, tekrar.Oncelik);
    }

    [Theory]
    [InlineData(true, OlaySeviyesi.Kritik, 1, null, KartDurumu.Acil)]
    [InlineData(false, OlaySeviyesi.Yuksek, 1, null, KartDurumu.Dikkat)]
    [InlineData(false, null, 13, null, KartDurumu.Dikkat)]                  // 13 saattir haber yok
    [InlineData(false, null, 1, RiskDuzeyi.Orta, KartDurumu.Dikkat)]
    [InlineData(false, OlaySeviyesi.Orta, 1, null, KartDurumu.Izlenmeli)]
    [InlineData(false, null, 1, RiskDuzeyi.Dusuk, KartDurumu.Izlenmeli)]
    [InlineData(false, null, -1, null, KartDurumu.Izlenmeli)]               // hiç kayıt yok
    [InlineData(false, null, 1, null, KartDurumu.Iyi)]
    public void GenelDurum_EnKotuSinyaldenBelirlenir(bool acil, OlaySeviyesi? enYuksek, int saatOnce, RiskDuzeyi? analiz, KartDurumu beklenen)
    {
        var ozet = enYuksek is null ? null : new AcikOlayOzeti(1, 1, enYuksek.Value, acil);
        DateTime? belirti = saatOnce < 0 ? null : Simdi.AddHours(-saatOnce);
        Assert.Equal(beklenen, YakinPaneliKurallari.GenelDurum(ozet, belirti, analiz, Simdi));
    }

    [Theory]
    [InlineData(30, "az önce")]
    [InlineData(600, "10 dk önce")]
    [InlineData(3 * 3600 + 59, "3 saat önce")]
    [InlineData(2 * 86400, "2 gün önce")]
    public void GecenSure_OkunurMetin(int saniye, string beklenen) =>
        Assert.Equal(beklenen, YakinPaneliKurallari.GecenSure(Simdi.AddSeconds(-saniye), Simdi));

    // ---------- Bildirim planlama ----------

    [Fact]
    public async Task Planlama_YalnizcaTercihiUyanYakinaBildirimOlusturur_BirKez()
    {
        var orta = OlayEkle(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Orta);
        var yuksek = OlayEkle(OlayTuru.Sessizlik, OlaySeviyesi.Yuksek);

        Assert.Equal(2, await _bildirim.OlayBildirimleriniPlanlaAsync());
        Assert.Equal(0, await _bildirim.OlayBildirimleriniPlanlaAsync());   // ikinci tur yeni kayıt açmaz

        Assert.Equal(new int?[] { _hassas.Id }, Bildirimler(orta.Id).Select(b => b.BakiciId));
        Assert.Equal(new int?[] { _hassas.Id, _varsayilan.Id }, Bildirimler(yuksek.Id).Select(b => b.BakiciId).Order());
        Assert.All(Bildirimler(yuksek.Id), b => Assert.Equal((BildirimDurumu.Bekliyor, false), (b.Durum, b.YukseltmeMi)));
        Assert.True(_db.Context.Olaylar.All(o => o.BildirimPlanlandi));
    }

    [Fact]
    public async Task Planlama_AcilButonuIkinciKezPlanlamaz_CozulmusOlayaBildirimYok()
    {
        var acil = await _olay.AcilButonAsync(_yasli.Id);
        var cozulmus = OlayEkle(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Kritik, durum: OlayDurumu.Cozuldu);

        Assert.Equal(1, await _bildirim.OlayBildirimleriniPlanlaAsync());   // yalnızca çözülmüş olan (acil zaten planlı)

        Assert.Equal(2, Bildirimler(acil.Id).Count);                        // acil: her iki yakın, bir kez
        Assert.Empty(Bildirimler(cozulmus.Id));
    }

    [Fact]
    public async Task Planlama_YakiniOlmayanYasliIcinOlayIsaretlenir()
    {
        var yalniz = new Yasli { Ad = "Yalnız", Soyad = "Y", DogumTarihi = new DateOnly(1940, 1, 1) };
        _db.Context.Add(yalniz);
        var olay = OlayEkle(OlayTuru.Sessizlik, OlaySeviyesi.Yuksek, yalniz);

        await _bildirim.OlayBildirimleriniPlanlaAsync();

        Assert.Empty(Bildirimler(olay.Id));
        Assert.True(_db.Context.Olaylar.Single(o => o.Id == olay.Id).BildirimPlanlandi);
    }

    // ---------- Acil durum yükseltmesi ----------

    [Fact]
    public async Task Yukseltme_BesDakikaGorulmeyenAcil_TumYakinlaraTekrarBildirimi_BirKez()
    {
        var acil = await _olay.AcilButonAsync(_yasli.Id);

        _saat.IleriAl(TimeSpan.FromMinutes(4));
        Assert.Equal(0, await _bildirim.AcilYukseltmeleriIsleAsync());

        _saat.IleriAl(TimeSpan.FromMinutes(1));
        Assert.Equal(1, await _bildirim.AcilYukseltmeleriIsleAsync());
        _saat.IleriAl(TimeSpan.FromMinutes(10));
        Assert.Equal(0, await _bildirim.AcilYukseltmeleriIsleAsync());     // bir kez

        var tekrarlar = Bildirimler(acil.Id).Where(b => b.YukseltmeMi).ToList();
        Assert.Equal(2, tekrarlar.Count);
        Assert.Equal(Simdi.AddMinutes(5), _db.Context.Olaylar.Single(o => o.Id == acil.Id).YukseltmeZamani);

        // Gönderimde tekrar başlığı kullanılır.
        await _bildirim.BekleyenleriGonderAsync();
        Assert.Equal(2, _kanal.Gonderilenler.Count(m => m.Baslik.StartsWith("TEKRAR – ACİL")));
        Assert.Equal(2, _kanal.Gonderilenler.Count(m => m.Baslik.StartsWith("ACİL")));
    }

    [Fact]
    public async Task Yukseltme_BiriGordumDeyinceYapilmaz()
    {
        var acil = await _olay.AcilButonAsync(_yasli.Id);
        _saat.IleriAl(TimeSpan.FromMinutes(2));
        await _olay.GorulduIsaretleAsync(acil.Id, _varsayilan.Id);

        _saat.IleriAl(TimeSpan.FromMinutes(10));

        Assert.Equal(0, await _bildirim.AcilYukseltmeleriIsleAsync());
        Assert.DoesNotContain(Bildirimler(acil.Id), b => b.YukseltmeMi);
    }

    // ---------- Tercih ----------

    [Fact]
    public async Task Tercih_KaydedilirVeGecersizDegerReddedilir()
    {
        Assert.Equal(OlaySeviyesi.Yuksek, await _bildirim.TercihGetirAsync(_varsayilan.Id));

        await _bildirim.TercihGuncelleAsync(_varsayilan.Id, OlaySeviyesi.Orta);
        Assert.Equal(OlaySeviyesi.Orta, await _bildirim.TercihGetirAsync(_varsayilan.Id));

        await Assert.ThrowsAsync<ArgumentException>(() => _bildirim.TercihGuncelleAsync(_varsayilan.Id, (OlaySeviyesi)9));
        await Assert.ThrowsAsync<ArgumentException>(() => _bildirim.TercihGuncelleAsync(_varsayilan.Id, 0));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _bildirim.TercihGuncelleAsync(999_999, OlaySeviyesi.Orta));
        Assert.Equal(OlaySeviyesi.Orta, await _bildirim.TercihGetirAsync(_varsayilan.Id));
    }

    [Fact]
    public void Veritabani_GecersizTercihiKabulEtmez()
    {
        _hassas.EnAzBildirimSeviyesi = (OlaySeviyesi)7;
        Assert.ThrowsAny<Exception>(() => _db.Context.SaveChanges());     // CK_Bakici_BildirimSeviyesi
    }

    // ---------- Yakın paneli ----------

    [Fact]
    public async Task Kartlar_BakiciYalnizcaKendiYaslilariniGorur_AcilOlanBasta()
    {
        OlayEkle(OlayTuru.Sessizlik, OlaySeviyesi.Yuksek, _digerYasli);
        await _olay.AcilButonAsync(_yasli.Id);
        OlayEkle(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Orta);

        var kart = Assert.Single(await _panel.KartlariGetirAsync(_hassas.Id));
        Assert.Equal((_yasli.Id, KartDurumu.Acil, 2, OlaySeviyesi.Kritik, true),
            (kart.Yasli.Id, kart.Durum, kart.AcikOlay, kart.EnYuksekSeviye!.Value, kart.AcilVar));

        var hepsi = await _panel.KartlariGetirAsync(null);                  // yönetici
        Assert.Equal(new[] { _yasli.Id, _digerYasli.Id }, hepsi.Select(k => k.Yasli.Id));
        Assert.Equal(KartDurumu.Dikkat, hepsi[1].Durum);
    }

    [Fact]
    public async Task Rozet_CozulmemisOlaylariSayar_SahiplikeGore()
    {
        OlayEkle(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Orta);
        OlayEkle(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Orta, durum: OlayDurumu.Goruldu);
        OlayEkle(OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Orta, durum: OlayDurumu.Cozuldu);
        OlayEkle(OlayTuru.AcilButon, OlaySeviyesi.Kritik, _digerYasli);

        Assert.Equal(new(2, false), await _panel.RozetGetirAsync(_hassas.Id));
        Assert.Equal(new(1, true), await _panel.RozetGetirAsync(_baskasi.Id));
        Assert.Equal(new(3, true), await _panel.RozetGetirAsync(null));
    }
}

/// <summary>Hafta 11 sayfaları: tercih formu (doğrulama, rol), panel kartları ve menü rozeti (sahiplik).</summary>
public class YakinPaneliSayfaTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public YakinPaneliSayfaTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Redirect, (await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola)).StatusCode);
        return istemci;
    }

    private static async Task<HttpResponseMessage> TercihGonderAsync(HttpClient istemci, string deger) =>
        await istemci.PostAsync("/Hesap/Bildirim?handler=Tercih", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["EnAzSeviye"] = deger,
            ["__RequestVerificationToken"] = await UygulamaFabrikasi.TokenAlAsync(istemci, "/Hesap/Bildirim"),
        }));

    private OlaySeviyesi Tercih(string eposta) => _fabrika.Sorgula(c => c.Bakicilar.Single(b => b.Eposta == eposta).EnAzBildirimSeviyesi);

    [Fact]
    public async Task Tercih_KaydedilirGecersizDegerReddedilir()
    {
        var can = await GirisliAsync("can@ornek.test");

        Assert.Equal(HttpStatusCode.Redirect, (await TercihGonderAsync(can, "Orta")).StatusCode);
        Assert.Equal(OlaySeviyesi.Orta, Tercih("can@ornek.test"));
        Assert.Contains("Orta ve üstü olaylar bildirilecek", WebUtility.HtmlDecode(await can.GetStringAsync("/Hesap/Bildirim")));

        await TercihGonderAsync(can, "abc");
        Assert.Contains("Geçersiz bildirim seviyesi", WebUtility.HtmlDecode(await can.GetStringAsync("/Hesap/Bildirim")));
        await TercihGonderAsync(can, "9");
        Assert.Equal(OlaySeviyesi.Orta, Tercih("can@ornek.test"));
    }

    [Fact]
    public async Task Tercih_YasliDegistiremez()
    {
        var ayse = await GirisliAsync("ayse@ornek.test");

        var yanit = await ayse.GetAsync("/Hesap/Bildirim");

        Assert.Contains("ErisimEngellendi", yanit.Headers.Location?.OriginalString ?? "");
    }

    [Fact]
    public async Task GenelBakis_KartlarVeRozetYalnizcaKendiYaslilari()
    {
        var hasanId = _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == "Hasan").Id);
        _fabrika.Sorgula(c =>
        {
            c.Olaylar.Add(new Olay { YasliId = hasanId, Tur = OlayTuru.AcilButon, Seviye = OlaySeviyesi.Kritik, Aciklama = "ROZET-TESTI",
                OlusmaZamani = DateTime.Now, BildirimPlanlandi = true });
            return c.SaveChanges();
        });

        var murat = await GirisliAsync("murat@ornek.test");      // Hasan'a bakıyor
        var muratSayfa = WebUtility.HtmlDecode(await murat.GetStringAsync("/"));
        Assert.Contains("Yaşlıların durumu", muratSayfa);
        Assert.Contains("aria-label=\"Hasan Uydurma: Acil\"", muratSayfa);
        Assert.Contains("id=\"acik-olay-rozeti\"", muratSayfa);
        Assert.Contains("text-bg-danger", muratSayfa);

        var selin = await GirisliAsync("selin@ornek.test");      // Hasan'a bakmıyor
        var selinSayfa = WebUtility.HtmlDecode(await selin.GetStringAsync("/"));
        Assert.DoesNotContain("Hasan Uydurma", selinSayfa);
        Assert.DoesNotContain("ROZET-TESTI", selinSayfa);
    }
}
