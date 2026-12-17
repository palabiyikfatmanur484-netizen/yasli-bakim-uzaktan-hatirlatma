using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using YasliBakim.Business.Concrete;
using YasliBakim.Business.Kurallar;
using YasliBakim.Business.YapayZeka;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;
using yaslibakimapp.Entegrasyon;

namespace YasliBakim.Tests;

// Hafta 10: yapay zekâ bileşeni — aktivite anomali tespiti. Özet çıkarma, kural sinyalleri, istem (anonimlik),
// model çıktısının doğrulanması, kural + model birleştirmesi, yedeğe düşme ve olay açma.
public class AktiviteAnalizTestleri : IDisposable
{
    private readonly TestVeritabani _db = new();
    private static readonly DateTime Simdi = DateTime.Today.AddHours(12);
    private readonly SabitSaat _saat = new(Simdi);
    private readonly SahteYapayZeka _yapayZeka = new();
    private readonly AktiviteAnalizManager _analiz;
    private readonly Yasli _yasli;
    private readonly Bakici _bakici;
    private readonly Bakici _digerBakici;
    private readonly Hatirlatma _ilac;

    public AktiviteAnalizTestleri()
    {
        var c = _db.Context;
        _analiz = new AktiviteAnalizManager(new EfAktiviteAnaliziRepository(c), new EfAktiviteKaydiRepository(c),
            new EfOlayRepository(c), new EfYasliRepository(c), new EfGenericRepository<YasliBakici>(c),
            _yapayZeka, _saat, NullLogger<AktiviteAnalizManager>.Instance);

        _yasli = new Yasli
        {
            Ad = "Gizliad", Soyad = "Gizlisoyad", DogumTarihi = new DateOnly(1945, 1, 1), Telefon = "0500 000 99 99",
            Adres = "Gizli Mah. No:1", KronikHastaliklar = "GizliHastalik",
        };
        _bakici = new Bakici { Ad = "Ba", Soyad = "Kıcı", Eposta = "b@ornek.test", Telefon = "0500 000 00 01", Rol = BakiciRolu.AileYakini };
        _digerBakici = new Bakici { Ad = "Di", Soyad = "Ğer", Eposta = "d@ornek.test", Telefon = "0500 000 00 02", Rol = BakiciRolu.AileYakini };
        _ilac = new Hatirlatma { Yasli = _yasli, Baslik = "Tansiyon ilacı", Tur = HatirlatmaTuru.Ilac, Saat = new TimeOnly(8, 0), BaslangicTarihi = DateOnly.FromDateTime(Simdi.AddDays(-30)) };
        c.AddRange(_yasli, _bakici, _digerBakici, _ilac, new YasliBakici { Yasli = _yasli, Bakici = _bakici });
        c.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    // ---------- Veri hazırlama ----------

    private void Gun(int gunOnce, RuhHali ruh, int agri, int aktiviteDk, params AktiviteDurumu[] dozlar)
    {
        // Kayıtlar Simdi'ye göre tam gün kaydırılır: "7 gün önce" son dönemde, "8 gün önce" önceki dönemde kalır.
        var gun = Simdi.AddDays(-gunOnce).AddHours(1);
        var c = _db.Context;
        c.AktiviteKayitlari.Add(new AktiviteKaydi { Yasli = _yasli, Tur = AktiviteTuru.GunlukDurum, RuhHali = ruh, AgriSeviyesi = agri,
            KayitZamani = gun, Not = "GizliNot" });
        if (aktiviteDk > 0)
            c.AktiviteKayitlari.Add(new AktiviteKaydi { Yasli = _yasli, Tur = AktiviteTuru.Aktivite, Kategori = AktiviteKategorisi.Yuruyus,
                SureDakika = aktiviteDk, KayitZamani = gun.AddMinutes(10) });
        for (var i = 0; i < dozlar.Length; i++)
            c.AktiviteKayitlari.Add(new AktiviteKaydi { Yasli = _yasli, Hatirlatma = _ilac, Tur = AktiviteTuru.HatirlatmaOnayi,
                Durum = dozlar[i], PlanlananZaman = gun.AddMinutes(20 + 5 * i), KayitZamani = gun.AddMinutes(20 + 5 * i) });
        c.SaveChanges();
    }

    // Önceki hafta iyi; son hafta ağrı, ruh hali, aktivite ve ilaç uyumu birlikte kötüleşmiş.
    private void KotulesenIkiHafta()
    {
        for (var g = 8; g <= 14; g++)
            Gun(g, RuhHali.Iyi, 2, 40, AktiviteDurumu.Tamamlandi, AktiviteDurumu.Tamamlandi);
        for (var g = 1; g <= 7; g++)
            Gun(g, RuhHali.Kotu, 6, 10, AktiviteDurumu.Tamamlandi, AktiviteDurumu.Kacirildi);
    }

    private void NormalIkiHafta()
    {
        for (var g = 1; g <= 14; g++)
            Gun(g, RuhHali.Iyi, 2, 40, AktiviteDurumu.Tamamlandi, AktiviteDurumu.Tamamlandi);
    }

    private AktiviteOzeti Ozet() =>
        AktiviteAnalizKurallari.OzetCikar(_db.Context.AktiviteKayitlari.ToList(),
            _db.Context.AktiviteKayitlari.Where(a => a.Tur == AktiviteTuru.HatirlatmaOnayi).ToList()
                .Select(a => { a.Hatirlatma = _ilac; return a; }), Simdi);

    private static string Yanit(bool anomali, string duzey, string gerekceler = "[]", string oneri = "\"\"") =>
        $$"""{"anomali_var":{{(anomali ? "true" : "false")}},"duzey":"{{duzey}}","gerekceler":{{gerekceler}},"oneri":{{oneri}}}""";

    private static readonly AktiviteOzeti DoluOzet = new(
        new DonemOzeti(7, 14, 7, 0, 7, 50, 7, 4, 6, 7, 70, 7),
        new DonemOzeti(7, 14, 14, 0, 0, 100, 7, 2, 2, 2, 280, 7));

    // ---------- 1) Özet ----------

    [Fact]
    public void OzetCikar_IkiDonemiAyirir_UyumuVeOrtalamalariHesaplar()
    {
        KotulesenIkiHafta();

        var ozet = Ozet();

        Assert.Equal((7, 14, 7, 7, 50.0), (ozet.Son.KayitliGun, ozet.Son.PlanlananDoz, ozet.Son.AlinanDoz, ozet.Son.KacirilanDoz, ozet.Son.IlacUyumuYuzde!.Value));
        Assert.Equal(100.0, ozet.Onceki.IlacUyumuYuzde);
        Assert.Equal((6.0, 4.0, 70), (ozet.Son.OrtAgri!.Value, ozet.Son.OrtRuhHali!.Value, ozet.Son.AktiviteDakika));
        Assert.Equal((2.0, 2.0, 280), (ozet.Onceki.OrtAgri!.Value, ozet.Onceki.OrtRuhHali!.Value, ozet.Onceki.AktiviteDakika));
    }

    [Fact]
    public void OzetCikar_SistemKacirildiKaydiKayitliGunSayilmaz_VeriYoksaNull()
    {
        // Son hafta yaşlı hiçbir şey yapmamış; yalnızca sistem dozları "Kaçırıldı" işaretlemiş.
        for (var g = 1; g <= 7; g++)
            _db.Context.AktiviteKayitlari.Add(new AktiviteKaydi { Yasli = _yasli, Hatirlatma = _ilac, Tur = AktiviteTuru.HatirlatmaOnayi,
                Durum = AktiviteDurumu.Kacirildi, PlanlananZaman = Simdi.AddDays(-g), KayitZamani = Simdi.AddDays(-g) });
        _db.Context.SaveChanges();

        var ozet = Ozet();

        Assert.Equal(0, ozet.Son.KayitliGun);
        Assert.Equal(0.0, ozet.Son.IlacUyumuYuzde);
        Assert.Null(ozet.Son.OrtAgri);
        Assert.Null(ozet.Onceki.IlacUyumuYuzde);
    }

    // ---------- 2) Kural ----------

    [Fact]
    public void Kural_VeriYetersizse_YokVeVeriEksikligi()
    {
        Gun(1, RuhHali.CokKotu, 9, 0);
        Gun(2, RuhHali.CokKotu, 9, 0);

        var kural = AktiviteAnalizKurallari.KuralUygula(Ozet());

        Assert.False(kural.VeriYeterli);
        Assert.Equal(RiskDuzeyi.Yok, kural.Duzey);
        Assert.Equal("veri_eksikligi", Assert.Single(kural.Sinyaller).Alan);
    }

    [Fact]
    public void Kural_BelirginKotulesme_YuksekVeHerOlcuIcinSinyal()
    {
        KotulesenIkiHafta();

        var kural = AktiviteAnalizKurallari.KuralUygula(Ozet());

        Assert.Equal(RiskDuzeyi.Yuksek, kural.Duzey);
        Assert.Equal(new[] { "agri", "aktivite", "ilac_uyumu", "ruh_hali" }, kural.Sinyaller.Select(s => s.Alan).Order());
    }

    [Fact]
    public void Kural_NormalHafta_SinyalYok()
    {
        NormalIkiHafta();

        var kural = AktiviteAnalizKurallari.KuralUygula(Ozet());

        Assert.True(kural.VeriYeterli);
        Assert.Equal(RiskDuzeyi.Yok, kural.Duzey);
        Assert.Empty(kural.Sinyaller);
    }

    [Fact]
    public void Kural_UcOrtaSinyalBirlikte_YuksegeCikar()
    {
        // Ağrı +2 (Orta), ruh hali +1,5 (Orta), aktivite oranı 0,4 (Orta); hiçbiri tek başına Yüksek değil.
        var ozet = new AktiviteOzeti(
            new DonemOzeti(7, 0, 0, 0, 0, null, 7, 3.5, 4, 5, 40, 2),
            new DonemOzeti(7, 0, 0, 0, 0, null, 7, 2, 2, 3, 100, 4));

        var kural = AktiviteAnalizKurallari.KuralUygula(ozet);

        Assert.All(kural.Sinyaller, s => Assert.Equal(RiskDuzeyi.Orta, s.Duzey));
        Assert.Equal(RiskDuzeyi.Yuksek, kural.Duzey);
    }

    [Fact]
    public void Kural_AzDozdaYuzdeKarsilastirilmaz()
    {
        // 2 dozdan 2'si → 2 dozdan 1'i: %50 düşüş görünür ama sayı küçük, sinyal üretmez (yanlış alarm).
        var ozet = new AktiviteOzeti(
            new DonemOzeti(5, 2, 1, 0, 1, 50, 5, 2, 2, 2, 0, 0),
            new DonemOzeti(5, 2, 2, 0, 0, 100, 5, 2, 2, 2, 0, 0));

        Assert.Equal(RiskDuzeyi.Yok, AktiviteAnalizKurallari.KuralUygula(ozet).Duzey);
    }

    // ---------- 3) İstem ----------

    [Fact]
    public void Istem_KisiselVeriIcermez_YalnizcaSayisalOzetGider()
    {
        KotulesenIkiHafta();
        var ozet = Ozet();

        var istek = AktiviteAnalizKurallari.IstemOlustur(ozet, AktiviteAnalizKurallari.KuralUygula(ozet));

        var tum = istek.Sistem + istek.Kullanici;
        foreach (var gizli in new[] { "Gizliad", "Gizlisoyad", "0500", "Gizli Mah", "GizliHastalik", "GizliNot", "Tansiyon", _yasli.Id.ToString() + "\"" })
            Assert.DoesNotContain(gizli, tum);
        Assert.Contains("\"son_7_gun\"", istek.Kullanici);
        Assert.Contains("\"ilac_uyumu_yuzde\":50", istek.Kullanici);
        Assert.Contains("kural düzeyi: yuksek", istek.Kullanici);
    }

    [Fact]
    public void CiktiSemasi_GecerliJsonVeSozlukleriIcerir()
    {
        using var sema = JsonDocument.Parse(AktiviteAnalizKurallari.CiktiSemasi);
        var ozellikler = sema.RootElement.GetProperty("properties");
        Assert.Equal(4, ozellikler.GetProperty("duzey").GetProperty("enum").GetArrayLength());
        Assert.Equal(AktiviteAnalizKurallari.Alanlar.Count,
            ozellikler.GetProperty("gerekceler").GetProperty("items").GetProperty("properties").GetProperty("alan").GetProperty("enum").GetArrayLength());
        Assert.False(sema.RootElement.GetProperty("additionalProperties").GetBoolean());
    }

    // ---------- 4) Doğrulama ----------

    [Fact]
    public void Dogrula_GecerliYanit_KararaCevrilir()
    {
        var ham = Yanit(true, "orta", """[{"alan":"agri","aciklama":"Ortalama ağrı 2'den 6'ya çıktı."}]""", "\"Bugün arayıp ağrısını sorun. Dozlarını kesinlikle aksatmasın.\"");

        var sonuc = AktiviteAnalizKurallari.YanitiDogrula(ham, DoluOzet);

        Assert.True(sonuc.Gecerli, sonuc.Hata);
        Assert.Equal(RiskDuzeyi.Orta, sonuc.Karar!.Duzey);
        Assert.Equal("agri", Assert.Single(sonuc.Karar.Gerekceler).Alan);
        Assert.StartsWith("Bugün arayıp", sonuc.Karar.Oneri);
    }

    [Fact]
    public void Dogrula_KodBlogundakiJsonAyiklanir()
    {
        var sonuc = AktiviteAnalizKurallari.YanitiDogrula("```json\n" + Yanit(false, "yok") + "\n```", DoluOzet);

        Assert.True(sonuc.Gecerli, sonuc.Hata);
        Assert.Null(sonuc.Karar!.Oneri);   // boş öneri null'a çevrilir
    }

    public static TheoryData<string?, string> GecersizYanitlar => new()
    {
        { null, "Boş" },
        { "   ", "Boş" },
        { "Bu hafta her şey yolunda görünüyor.", "JSON değil" },
        { "[1,2]", "nesnesi değil" },
        { """{"duzey":"yok","gerekceler":[],"oneri":""}""", "anomali_var" },
        { Yanit(true, "kritik", """[{"alan":"agri","aciklama":"x"}]"""), "duzey" },
        { """{"anomali_var":"evet","duzey":"orta","gerekceler":[],"oneri":""}""", "anomali_var" },
        { Yanit(true, "orta", """{"alan":"agri"}"""), "dizi değil" },
        { Yanit(true, "orta", """[{"alan":"uyku","aciklama":"Uykusu azalmış."}]"""), "Bilinmeyen gerekçe alanı" },
        { Yanit(true, "orta", """[{"alan":"agri"}]"""), "'alan' ve 'aciklama'" },
        { Yanit(true, "orta", """[{"alan":"agri","aciklama":"  "}]"""), "boş ya da" },
        { Yanit(true, "orta", "[{\"alan\":\"agri\",\"aciklama\":\"" + new string('a', 301) + "\"}]"), "boş ya da" },
        { Yanit(false, "orta"), "Tutarsız" },
        { Yanit(true, "yok", """[{"alan":"agri","aciklama":"Ağrı arttı."}]"""), "Tutarsız" },
        { Yanit(true, "yuksek"), "gerekçe yok" },
        { Yanit(true, "orta", "[" + string.Join(",", Enumerable.Repeat("""{"alan":"agri","aciklama":"Ağrı arttı."}""", 6)) + "]"), "En fazla 5" },
        { Yanit(true, "orta", """[{"alan":"agri","aciklama":"Ağrı arttı."}]""", "\"Ağrı kesici dozunu artırın.\""), "ilaç/doz" },
        { Yanit(true, "orta", """[{"alan":"ilac_uyumu","aciklama":"İlacı bırakmayı düşünebilir; ilacını kesmesi gerekebilir."}]"""), "ilaç/doz" },
        { Yanit(true, "orta", """[{"alan":"agri","aciklama":"Ağrı arttı."}]""", "42"), "metin değil" },
    };

    [Theory]
    [MemberData(nameof(GecersizYanitlar))]
    public void Dogrula_GecersizYanitReddedilir(string? ham, string beklenenHata)
    {
        var sonuc = AktiviteAnalizKurallari.YanitiDogrula(ham, DoluOzet);

        Assert.False(sonuc.Gecerli);
        Assert.Null(sonuc.Karar);
        Assert.Contains(beklenenHata, sonuc.Hata);
    }

    [Fact]
    public void Dogrula_VerisiOlmayanOlcuyeDayananGerekceReddedilir()
    {
        // Hiç ağrı bildirimi yok; model "ağrı arttı" derse uydurmuştur.
        var agrisiz = new AktiviteOzeti(new DonemOzeti(5, 0, 0, 0, 0, null, 0, null, null, null, 100, 5),
                                        new DonemOzeti(5, 0, 0, 0, 0, null, 0, null, null, null, 300, 7));

        var sonuc = AktiviteAnalizKurallari.YanitiDogrula(Yanit(true, "orta", """[{"alan":"agri","aciklama":"Ağrı arttı."}]"""), agrisiz);

        Assert.False(sonuc.Gecerli);
        Assert.Contains("Dayanaksız", sonuc.Hata);
    }

    // ---------- Birleştirme ----------

    [Theory]
    [InlineData(RiskDuzeyi.Yok, RiskDuzeyi.Yuksek, RiskDuzeyi.Dusuk)]     // model tek başına olay açtıramaz
    [InlineData(RiskDuzeyi.Orta, RiskDuzeyi.Yok, RiskDuzeyi.Dusuk)]      // en çok bir düzey indirebilir
    [InlineData(RiskDuzeyi.Yuksek, RiskDuzeyi.Yok, RiskDuzeyi.Yuksek)]   // yüksek kural sinyali gizlenemez
    [InlineData(RiskDuzeyi.Dusuk, RiskDuzeyi.Yuksek, RiskDuzeyi.Orta)]
    [InlineData(RiskDuzeyi.Dusuk, RiskDuzeyi.Dusuk, RiskDuzeyi.Dusuk)]
    [InlineData(RiskDuzeyi.Orta, null, RiskDuzeyi.Orta)]                 // model yoksa kural
    public void SonDuzey_KuraldanEnCokBirDuzeyFarkli(RiskDuzeyi kural, RiskDuzeyi? model, RiskDuzeyi beklenen) =>
        Assert.Equal(beklenen, AktiviteAnalizKurallari.SonDuzey(kural, model));

    // ---------- Servis ----------

    private List<Olay> OruntuOlaylari() => _db.Context.Olaylar.Where(o => o.Tur == OlayTuru.AktiviteOruntusu).ToList();

    [Fact]
    public async Task YapayZekaKapali_KuralSonucuKaydedilir_YuksekOlayAcilir()
    {
        KotulesenIkiHafta();

        var analiz = await _analiz.AnalizEtAsync(_yasli.Id, _bakici.Id);

        Assert.Empty(_yapayZeka.Istekler);
        Assert.Equal((AnalizKaynagi.Kural, RiskDuzeyi.Yuksek, RiskDuzeyi.Yuksek), (analiz.Kaynak, analiz.KuralDuzeyi, analiz.SonucDuzeyi));
        var olay = Assert.Single(OruntuOlaylari());
        Assert.Equal((OlaySeviyesi.Yuksek, olay.Id), (olay.Seviye, analiz.OlayId!.Value));
        Assert.Contains("Ortalama ağrı 2 → 6", olay.Aciklama);
        Assert.Contains("\"son_7_gun\"", analiz.OzetJson);
    }

    [Fact]
    public async Task GecerliModelYaniti_Birlestirilir_KuralYokkenOlayAcilmaz()
    {
        NormalIkiHafta();
        _yapayZeka.Etkin = true;
        _yapayZeka.Yanit = _ => YapayZekaYaniti.Tamam(
            Yanit(true, "yuksek", """[{"alan":"aktivite","aciklama":"Aktivite 280 dk ile aynı, yine de dikkat."}]""", "\"Hafta sonu ziyaret edin.\""), "sahte-model");

        var analiz = await _analiz.AnalizEtAsync(_yasli.Id);

        Assert.Single(_yapayZeka.Istekler);
        Assert.Equal((AnalizKaynagi.YapayZeka, RiskDuzeyi.Yok, RiskDuzeyi.Yuksek, RiskDuzeyi.Dusuk),
            (analiz.Kaynak, analiz.KuralDuzeyi, analiz.YapayZekaDuzeyi!.Value, analiz.SonucDuzeyi));
        Assert.Equal(("sahte-model", "Hafta sonu ziyaret edin."), (analiz.Model, analiz.Oneri));
        Assert.Empty(OruntuOlaylari());   // yanlış alarm: model tek başına olay açtıramaz
    }

    [Fact]
    public async Task ModelAnomaliYokDese_KuralSinyalleriGizlenmez()
    {
        KotulesenIkiHafta();
        _yapayZeka.Etkin = true;
        _yapayZeka.Yanit = _ => YapayZekaYaniti.Tamam(Yanit(false, "yok"), "sahte-model");

        var analiz = await _analiz.AnalizEtAsync(_yasli.Id);

        Assert.Equal((AnalizKaynagi.YapayZeka, RiskDuzeyi.Yuksek), (analiz.Kaynak, analiz.SonucDuzeyi));
        Assert.Contains("Ortalama ağrı", analiz.Gerekceler);
        Assert.Single(OruntuOlaylari());
    }

    [Fact]
    public async Task GecersizModelYaniti_YedekKuralKullanilir_HamYanitSaklanir()
    {
        KotulesenIkiHafta();
        _yapayZeka.Etkin = true;
        _yapayZeka.Yanit = _ => YapayZekaYaniti.Tamam("Her şey yolunda.", "sahte-model");

        var analiz = await _analiz.AnalizEtAsync(_yasli.Id);

        Assert.Equal((AnalizKaynagi.YedekKural, RiskDuzeyi.Yuksek, (RiskDuzeyi?)null), (analiz.Kaynak, analiz.SonucDuzeyi, analiz.YapayZekaDuzeyi));
        Assert.Equal("Yanıt JSON değil.", analiz.Hata);
        Assert.Equal("Her şey yolunda.", analiz.YapayZekaYaniti);
        Assert.Single(OruntuOlaylari());
    }

    [Fact]
    public async Task ModelCagrisiBasarisiz_YedekKural()
    {
        KotulesenIkiHafta();
        _yapayZeka.Etkin = true;
        _yapayZeka.Yanit = _ => YapayZekaYaniti.Hatali("Zaman aşımı (60 sn).");

        var analiz = await _analiz.AnalizEtAsync(_yasli.Id);

        Assert.Equal((AnalizKaynagi.YedekKural, "Zaman aşımı (60 sn)."), (analiz.Kaynak, analiz.Hata));
    }

    [Fact]
    public async Task ModelIstemcisiIstisnaFirlatirsa_AnalizYineTamamlanir()
    {
        NormalIkiHafta();
        _yapayZeka.Etkin = true;
        _yapayZeka.Yanit = _ => throw new HttpRequestException("ağ yok");

        var analiz = await _analiz.AnalizEtAsync(_yasli.Id);

        Assert.Equal(AnalizKaynagi.YedekKural, analiz.Kaynak);
        Assert.Contains("HttpRequestException", analiz.Hata);
        Assert.Equal(1, _db.Context.AktiviteAnalizleri.Count());
    }

    [Fact]
    public async Task VeriYetersizse_ModelCagrilmaz()
    {
        Gun(1, RuhHali.CokKotu, 9, 0);
        _yapayZeka.Etkin = true;

        var analiz = await _analiz.AnalizEtAsync(_yasli.Id);

        Assert.Empty(_yapayZeka.Istekler);
        Assert.Equal((AnalizKaynagi.Kural, RiskDuzeyi.Yok), (analiz.Kaynak, analiz.SonucDuzeyi));
        Assert.Contains("en az 3 gün", analiz.Gerekceler);
    }

    [Fact]
    public async Task AyniYasliyaYediGunIcindeIkinciOruntuOlayiAcilmaz()
    {
        KotulesenIkiHafta();

        await _analiz.AnalizEtAsync(_yasli.Id);
        _saat.IleriAl(TimeSpan.FromDays(1));
        var ikinci = await _analiz.AnalizEtAsync(_yasli.Id);

        Assert.Equal(2, _db.Context.AktiviteAnalizleri.Count());
        Assert.Single(OruntuOlaylari());
        Assert.Null(ikinci.OlayId);
    }

    [Fact]
    public async Task Bakici_AtanmadigiYasliyiAnalizEdemez()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _analiz.AnalizEtAsync(_yasli.Id, _digerBakici.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _analiz.AnalizEtAsync(999_999));
        Assert.Empty(_db.Context.AktiviteAnalizleri);
    }

    [Fact]
    public async Task OtomatikAnaliz_YaslıBasinaGundeBirKez()
    {
        NormalIkiHafta();

        Assert.Equal(1, await _analiz.OtomatikAnalizEtAsync());
        _saat.IleriAl(TimeSpan.FromHours(23));
        Assert.Equal(0, await _analiz.OtomatikAnalizEtAsync());
        _saat.IleriAl(TimeSpan.FromHours(1));
        Assert.Equal(1, await _analiz.OtomatikAnalizEtAsync());
    }

    [Fact]
    public async Task SonAnalizler_BakiciYalnizcaKendiYaslisiniGorur_EnYeniAnalizGelir()
    {
        NormalIkiHafta();
        await _analiz.AnalizEtAsync(_yasli.Id);
        _saat.IleriAl(TimeSpan.FromHours(1));
        var yeni = await _analiz.AnalizEtAsync(_yasli.Id);

        var satir = Assert.Single(await _analiz.SonAnalizlerAsync(_bakici.Id));
        Assert.Equal(yeni.Id, satir.SonAnaliz!.Id);
        Assert.Empty(await _analiz.SonAnalizlerAsync(_digerBakici.Id));
    }
}

/// <summary>Claude API istemcisi: gerçek API yerine sahte HTTP yanıtı (ücret yok, ağ yok).</summary>
public class ClaudeAnalizcisiTestleri
{
    private static readonly YapayZekaIstegi Istek = new("sistem istemi", "Kayıt özeti: {}");

    private static ClaudeAnalizcisi Olustur(SahteHttpIsleyici isleyici, string? anahtar = "test-anahtari") =>
        new(new HttpClient(isleyici), Options.Create(new YapayZekaAyarlari { ApiKey = anahtar, ZamanAsimiSaniye = 5 }),
            new ConfigurationBuilder().Build(), NullLogger<ClaudeAnalizcisi>.Instance);

    private static string Mesaj(string metin, string durma = "end_turn") => JsonSerializer.Serialize(new
    {
        id = "msg_test", type = "message", role = "assistant", model = "claude-opus-5-5",
        content = new object[] { new { type = "text", text = metin } },
        stop_reason = durma, stop_sequence = (string?)null,
        usage = new { input_tokens = 10, output_tokens = 5 },
    });

    [Fact]
    public async Task AnahtarYoksa_KapaliVeIstekGonderilmez()
    {
        var isleyici = SahteHttpIsleyici.Sabit(HttpStatusCode.OK, Mesaj("{}"));
        var analizci = Olustur(isleyici, anahtar: null);

        Assert.False(analizci.Etkin);
        Assert.False((await analizci.AnalizEtAsync(Istek)).Basarili);
        Assert.Empty(isleyici.Istekler);
    }

    [Fact]
    public async Task BasariliYanit_MetinDoner_IstekSemaVeYedekModelIcerir()
    {
        var isleyici = SahteHttpIsleyici.Sabit(HttpStatusCode.OK, Mesaj("""{"anomali_var":false}"""));
        var analizci = Olustur(isleyici);

        var yanit = await analizci.AnalizEtAsync(Istek);

        Assert.True(analizci.Etkin);
        Assert.True(yanit.Basarili, yanit.Hata);
        Assert.Equal(("""{"anomali_var":false}""", "claude-opus-5-5"), (yanit.Metin, yanit.Model));

        var (istek, govde) = Assert.Single(isleyici.Istekler);
        Assert.EndsWith("/v1/messages", istek.RequestUri!.AbsolutePath);
        Assert.Contains("server-side-fallback-2026-07-01", string.Join(",", istek.Headers.GetValues("anthropic-beta")));
        using var json = JsonDocument.Parse(govde!);
        var kok = json.RootElement;
        Assert.Equal("claude-opus-5-5", kok.GetProperty("model").GetString());
        Assert.Equal("json_schema", kok.GetProperty("output_config").GetProperty("format").GetProperty("type").GetString());
        Assert.Equal("low", kok.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.Equal("default", kok.GetProperty("fallbacks").GetString());
        Assert.Equal("sistem istemi", kok.GetProperty("system").GetString());
    }

    [Fact]
    public async Task Ret_HataOlarakDoner()
    {
        var yanit = await Olustur(SahteHttpIsleyici.Sabit(HttpStatusCode.OK, Mesaj("", "refusal"))).AnalizEtAsync(Istek);

        Assert.False(yanit.Basarili);
        Assert.Contains("reddetti", yanit.Hata);
    }

    [Fact]
    public async Task GecersizAnahtar_IstisnaFirlatmaz_HataDoner()
    {
        var govde = """{"type":"error","error":{"type":"authentication_error","message":"invalid x-api-key"}}""";

        var yanit = await Olustur(SahteHttpIsleyici.Sabit(HttpStatusCode.Unauthorized, govde)).AnalizEtAsync(Istek);

        Assert.False(yanit.Basarili);
        Assert.Equal("API anahtarı geçersiz.", yanit.Hata);
    }
}

/// <summary>Aktivite analizi sayfası: rol ve sahiplik denetimi, gerçek HTTP istekleriyle.</summary>
public class AnalizSayfaTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public AnalizSayfaTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Redirect, (await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola)).StatusCode);
        return istemci;
    }

    private static async Task<HttpResponseMessage> AnalizEtAsync(HttpClient istemci, int yasliId) =>
        await istemci.PostAsync($"/Analiz?handler=Analiz&yasliId={yasliId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = await UygulamaFabrikasi.TokenAlAsync(istemci, "/Analiz"),
        }));

    [Fact]
    public async Task Bakici_KendiYaslilariniGorur_AnalizEttirir_BaskasininkiniEttiremez()
    {
        var selin = await GirisliAsync("selin@ornek.test");   // Ayşe, Fatma, Zeynep
        var html = WebUtility.HtmlDecode(await selin.GetStringAsync("/Analiz"));
        Assert.Contains("Ayşe", html);
        Assert.DoesNotContain("Hasan", html);
        Assert.Contains("kapalı", html);   // testte yapay zekâ anahtarı yok

        var ayseId = _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == "Ayşe").Id);
        var hasanId = _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == "Hasan").Id);

        Assert.Equal(HttpStatusCode.Redirect, (await AnalizEtAsync(selin, ayseId)).StatusCode);
        Assert.True(_fabrika.Sorgula(c => c.AktiviteAnalizleri.Any(a => a.YasliId == ayseId)));

        var yasak = await AnalizEtAsync(selin, hasanId);
        Assert.True(yasak.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect);
        if (yasak.StatusCode == HttpStatusCode.Redirect)
            Assert.Contains("ErisimEngellendi", yasak.Headers.Location!.OriginalString);
        Assert.False(_fabrika.Sorgula(c => c.AktiviteAnalizleri.Any(a => a.YasliId == hasanId)));
    }

    [Fact]
    public async Task Yasli_AnalizSayfasinaGiremez()
    {
        var ayse = await GirisliAsync("ayse@ornek.test");

        var yanit = await ayse.GetAsync("/Analiz");

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Contains("ErisimEngellendi", yanit.Headers.Location!.OriginalString);
    }
}
