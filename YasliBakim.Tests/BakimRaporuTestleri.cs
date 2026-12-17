using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging.Abstractions;
using YasliBakim.Business.Concrete;
using YasliBakim.Business.Kurallar;
using YasliBakim.Business.Raporlama;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;
using yaslibakimapp.Grafikler;

namespace YasliBakim.Tests;

// Hafta 12: bakım raporu (toplama hesapları, eksik veri), dışa aktarma (CSV), grafikler (SVG).
public class BakimRaporuTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 17, 14, 0, 0);
    private static readonly DateTime Bas = new(2026, 12, 11);    // son 7 gün, bugün dahil: 11–17 Aralık

    private static AktiviteKaydi Durum(DateTime z, RuhHali? r, int? agri) =>
        new() { Tur = AktiviteTuru.GunlukDurum, KayitZamani = z, RuhHali = r, AgriSeviyesi = agri };

    private static AktiviteKaydi Aktivite(DateTime z, int dk, AktiviteKategorisi k = AktiviteKategorisi.Yuruyus) =>
        new() { Tur = AktiviteTuru.Aktivite, KayitZamani = z, SureDakika = dk, Kategori = k };

    private static AktiviteKaydi Onay(DateTime planlanan, AktiviteDurumu d, HatirlatmaTuru tur = HatirlatmaTuru.Ilac) =>
        new() { Tur = AktiviteTuru.HatirlatmaOnayi, PlanlananZaman = planlanan, KayitZamani = planlanan.AddMinutes(10), Durum = d,
            Hatirlatma = new Hatirlatma { Baslik = "x", Tur = tur } };

    private static BakimRaporu Hesapla(List<AktiviteKaydi> kayitlar, List<Olay>? olaylar = null, int gun = 7) =>
        BakimRaporuKurallari.Hesapla(1, "Ayşe Test", gun, Simdi, kayitlar,
            kayitlar.Where(k => k.Tur == AktiviteTuru.HatirlatmaOnayi), olaylar ?? [], 0);

    // 11: iki doz alındı (biri geç), durum + 30 dk yürüyüş · 12: yalnızca sistemin "kaçırıldı" kaydı (yaşam belirtisi değil)
    // 13: doz atlandı, kötü gün, aktivite yok · 14: su hatırlatması + 60 dk ziyaret · 15–17: hiç kayıt yok
    private static List<AktiviteKaydi> OrnekHafta() =>
    [
        Onay(Bas.AddHours(8), AktiviteDurumu.Tamamlandi), Onay(Bas.AddHours(19), AktiviteDurumu.Gecikti),
        Durum(Bas.AddHours(10), RuhHali.Iyi, 2), Aktivite(Bas.AddHours(11), 30),
        Onay(Bas.AddDays(1).AddHours(8), AktiviteDurumu.Kacirildi),
        Onay(Bas.AddDays(2).AddHours(8), AktiviteDurumu.Atlandi), Durum(Bas.AddDays(2).AddHours(9), RuhHali.Kotu, 6),
        Onay(Bas.AddDays(3).AddHours(12), AktiviteDurumu.Tamamlandi, HatirlatmaTuru.SuIcme),
        Aktivite(Bas.AddDays(3).AddHours(15), 60, AktiviteKategorisi.Sosyal),
    ];

    [Fact]
    public void DonemAraligi_BugunDahilGeriyeSayar_GecersizDonemReddedilir()
    {
        Assert.Equal((Bas, new DateTime(2026, 12, 18)), BakimRaporuKurallari.DonemAraligi(7, Simdi));
        Assert.Equal(new DateTime(2026, 9, 19), BakimRaporuKurallari.DonemAraligi(90, Simdi).Baslangic);
        Assert.Throws<ArgumentException>(() => BakimRaporuKurallari.DonemAraligi(10, Simdi));
        Assert.Throws<ArgumentException>(() => BakimRaporuKurallari.DonemAraligi(0, Simdi));
    }

    [Fact]
    public void Hesapla_UyumOrtalamalarVeAktivite_DogruHesaplanir()
    {
        var r = Hesapla(OrnekHafta());

        Assert.Equal((4, 1, 1, 1, 1), (r.Bu.PlanlananDoz, r.Bu.ZamanindaDoz, r.Bu.GecDoz, r.Bu.AtlananDoz, r.Bu.KacirilanDoz));
        Assert.Equal(50, r.Bu.IlacUyumuYuzde);                 // (zamanında + geç) / planlanan; su hatırlatması ilaç değil
        Assert.Equal(60, r.Bu.HatirlatmaUyumuYuzde);           // 3 / 5, tüm hatırlatmalar
        Assert.Equal(3, r.Bu.KayitliGun);                      // 11, 13, 14 (12'deki "kaçırıldı" yaşam belirtisi sayılmaz)
        Assert.Equal(4, r.Bu.OrtAgri);                         // (2 + 6) / 2: girilmeyen gün 0 sayılmaz
        Assert.Equal(6, r.Bu.EnYuksekAgri);
        Assert.Equal(3, r.Bu.OrtRuhHali);                      // (İyi=2 + Kötü=4) / 2
        Assert.Equal(2, r.Bu.DurumBildirimi);
        Assert.Equal(90, r.Bu.AktiviteDakika);
        Assert.Equal(30, r.Bu.GunlukAktiviteDakika);           // 90 / 3 kayıtlı gün (7'ye bölünse 12,9 çıkardı)
        Assert.Equal(42.9, r.Bu.KapsamYuzde);
        Assert.Equal([AktiviteKategorisi.Sosyal, AktiviteKategorisi.Yuruyus], r.Kategoriler.Select(k => k.Kategori!.Value));
    }

    [Fact]
    public void GunlukSeri_EksikGunBilinmiyor_KayitliAmaAktivitesizGunSifir()
    {
        var g = Hesapla(OrnekHafta()).Gunluk;

        Assert.Equal(7, g.Count);
        Assert.Equal(new DateOnly(2026, 12, 11), g[0].Gun);
        Assert.Equal((true, 100.0, 30), (g[0].KayitVar, g[0].IlacUyumuYuzde!.Value, g[0].AktiviteDakika!.Value));
        Assert.Equal((false, 0.0, (int?)null), (g[1].KayitVar, g[1].IlacUyumuYuzde!.Value, g[1].AktiviteDakika));  // bilinmiyor
        Assert.Equal(0, g[2].AktiviteDakika);                                   // kayıt var, aktivite yok
        Assert.Equal((4.0, 6), (g[2].RuhHali!.Value, g[2].Agri!.Value));
        Assert.Null(g[3].IlacUyumuYuzde);                                       // o gün ilaç dozu yok
        Assert.All(g.Skip(4), d => Assert.Equal((false, (double?)null, (int?)null), (d.KayitVar, d.RuhHali, d.AktiviteDakika)));
    }

    [Fact]
    public void GunlukSeri_AyniGunIkiDurumVarsaSonuncusuGecerli()
    {
        var g = Hesapla([Durum(Bas.AddHours(9), RuhHali.Kotu, 7), Durum(Bas.AddHours(20), RuhHali.Iyi, 1)]).Gunluk[0];

        Assert.Equal((2.0, 1), (g.RuhHali!.Value, g.Agri!.Value));
    }

    [Fact]
    public void Donemler_SinirAniBuDoneme_BirAnOncesiOncekiDonemeGirer()
    {
        var r = Hesapla([Aktivite(Bas, 10), Aktivite(Bas.AddSeconds(-1), 20), Aktivite(Bas.AddDays(-7), 40), Aktivite(Bas.AddDays(-7).AddSeconds(-1), 999)]);

        Assert.Equal(10, r.Bu.AktiviteDakika);
        Assert.Equal(60, r.Onceki.AktiviteDakika);              // 999'luk kayıt iki dönemin de dışında
        Assert.Equal(2, r.Onceki.KayitliGun);
    }

    [Fact]
    public void Uyarilar_EksikVeriAcikcaYazilir()
    {
        var u = Hesapla(OrnekHafta()).VeriUyarilari;

        Assert.Contains(u, m => m.StartsWith("7 günün 4 gününde yaşlıdan hiç kayıt yok"));
        Assert.Contains(u, m => m.StartsWith("Önceki dönemde veri yok"));
        Assert.Contains(u, m => m.Contains("bugünü de kapsıyor"));
        Assert.DoesNotContain(u, m => m.Contains("ilaç dozu kaydı yok"));

        var bos = Hesapla([]).VeriUyarilari;
        Assert.Contains(bos, m => m.StartsWith("Bu dönemde yaşlıdan hiç kayıt gelmedi"));
        Assert.Contains(bos, m => m.Contains("ilaç uyumu hesaplanamadı"));
        Assert.Null(Hesapla([]).Bu.IlacUyumuYuzde);
        Assert.Null(Hesapla([]).Bu.GunlukAktiviteDakika);
    }

    [Fact]
    public void Olaylar_TepkiOrtancasiYalnizcaOlculebilenlerden()
    {
        Olay O(OlayTuru tur, int? tepkiDk, OlayDurumu durum, int? cozulmeDk = null) => new()
        {
            Tur = tur, Seviye = OlaySeviyesi.Yuksek, OlusmaZamani = Bas.AddHours(10), Durum = durum,
            GorulmeZamani = tepkiDk is { } t ? Bas.AddHours(10).AddMinutes(t) : null,
            CozulmeZamani = cozulmeDk is { } c ? Bas.AddHours(10).AddMinutes(c) : null,
        };
        var olaylar = new List<Olay>
        {
            O(OlayTuru.AcilButon, 4, OlayDurumu.Cozuldu, 20),
            O(OlayTuru.KacirilanHatirlatma, 10, OlayDurumu.Goruldu),
            O(OlayTuru.KacirilanHatirlatma, null, OlayDurumu.Cozuldu, 300),   // özellikten önce kapatılmış
            O(OlayTuru.KacirilanHatirlatma, null, OlayDurumu.Acik),            // henüz görülmedi
        };

        var r = Hesapla([], olaylar);

        Assert.Equal((4, 1, 2), (r.Olaylar.Toplam, r.Olaylar.Acil, r.Olaylar.Cozulmemis));   // görüldü + açık
        Assert.Equal((7.0, 2), (r.Olaylar.OrtancaTepkiDakika!.Value, r.Olaylar.TepkisiOlculen));
        Assert.Equal((160.0, 2), (r.Olaylar.OrtancaCozulmeDakika!.Value, r.Olaylar.Cozulen));
        Assert.Equal(new TurSayisi(OlayTuru.KacirilanHatirlatma, 3), r.Olaylar.TureGore[0]);
        Assert.Contains(r.VeriUyarilari, m => m.StartsWith("1 olayın ilk tepki zamanı kayıtlı değil"));
        Assert.Contains(r.VeriUyarilari, m => m.StartsWith("1 olay henüz görülmedi"));
    }

    [Theory]
    [InlineData(new double[0], null)]
    [InlineData(new double[] { 5, 1, 3 }, 3.0)]
    [InlineData(new double[] { 10, 1, 3, 2 }, 2.5)]
    public void Ortanca(double[] degerler, double? beklenen) => Assert.Equal(beklenen, BakimRaporuKurallari.Ortanca(degerler));

    [Fact]
    public void Fark_BiriEksikseKarsilastirilmaz()
    {
        Assert.Equal(-12.5, BakimRaporuKurallari.Fark(70, 82.5));
        Assert.Null(BakimRaporuKurallari.Fark(70, null));
        Assert.Null(BakimRaporuKurallari.Fark(null, 70));
    }

    [Theory]
    [InlineData(null, "—")]
    [InlineData(35.4, "35 dk")]
    [InlineData(120.0, "2 sa")]
    [InlineData(130.0, "2 sa 10 dk")]
    [InlineData(1620.0, "1 gün 3 sa")]
    [InlineData(2880.0, "2 gün")]
    public void SureMetni(double? dakika, string beklenen) => Assert.Equal(beklenen, BakimRaporuKurallari.SureMetni(dakika));

    // ---------- CSV ----------

    [Theory]
    [InlineData(null, "")]
    [InlineData("Ayşe", "Ayşe")]
    [InlineData("=HYPERLINK(\"http://kotu.test\")", "\"'=HYPERLINK(\"\"http://kotu.test\"\")\"")]
    [InlineData("+90 555", "'+90 555")]
    [InlineData("-2", "'-2")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("a;b", "\"a;b\"")]
    [InlineData("satır\nsatır", "\"satır\nsatır\"")]
    public void Csv_Hucre_FormulEnjeksiyonunaVeAyracaKarsiKorunur(string? deger, string beklenen) =>
        Assert.Equal(beklenen, CsvYazici.Hucre(deger));

    [Fact]
    public void Csv_Rapor_BomTurkceSayiVeGunlukSatirlar()
    {
        var r = Hesapla(OrnekHafta());
        var bayt = CsvYazici.Kodla(CsvYazici.RaporCsv(r));

        Assert.Equal(Encoding.UTF8.GetPreamble(), bayt[..3]);
        var metin = Encoding.UTF8.GetString(bayt[3..]);
        Assert.Contains("İlaç uyumu (%);50;\r\n", metin);
        Assert.Contains("Ortalama ağrı (0–10);4;\r\n", metin);
        Assert.Contains("Günlük aktivite (dk, kayıtlı günler);30;", metin);
        Assert.Contains("12.12.2026;Hayır;1;0;0;;;\r\n", metin);           // eksik gün: boş hücre, 0 değil
        Assert.Contains("Ayşe Test", metin);
    }

    [Fact]
    public void Csv_Bildirim_ZararliAciklamaMetinOlarakYazilir()
    {
        var yasli = new Yasli { Ad = "Ayşe", Soyad = "T" };
        var b = new Bildirim
        {
            OlusturmaTarihi = Simdi, Durum = BildirimDurumu.Basarisiz, DenemeSayisi = 3, Hata = "ntfy 500",
            Olay = new Olay { Yasli = yasli, Tur = OlayTuru.AcilButon, Seviye = OlaySeviyesi.Kritik, Aciklama = "=cmd|' /C calc'!A0" },
        };

        var satirlar = CsvYazici.BildirimCsv([b]).Split("\r\n");

        Assert.StartsWith("Planlandı;Gönderildi;Yaşlı;Olay;", satirlar[0]);
        Assert.Equal("17.12.2026 14:00;;Ayşe T;Acil buton;Kritik;'=cmd|' /C calc'!A0;(silinmiş kullanıcı);Hayır;Başarısız;3;ntfy 500", satirlar[1]);
    }

    // ---------- SVG ----------

    private static List<GrafikNoktasi> Noktalar(params double?[] degerler) =>
        degerler.Select((d, i) => new GrafikNoktasi(new DateOnly(2026, 12, 1 + i), d, $"gün {i + 1}")).ToList();

    private static int Say(string metin, string aranan) => Regex.Matches(metin, Regex.Escape(aranan)).Count;

    [Fact]
    public void Svg_Cizgi_EksikGunCizgiyiBoler_TekNoktaDaireOlur()
    {
        var svg = SvgGrafik.Cizgi("Ağrı <test>", Noktalar(1, 2, null, 4, 5, null, 7), 0, 10, [0, 5, 10], t => t.ToString()).ToString()!;

        Assert.Equal(2, Say(svg, "class=\"seri-cizgi\""));      // [1,2] ve [4,5]; boş gün sıfıra inmez
        Assert.Equal(1, Say(svg, "class=\"seri-nokta\""));      // 7 hem tek başına hem son değer: tek daire
        Assert.Equal(7, Say(svg, "class=\"isabet\""));          // her gün için ipucu alanı
        Assert.Contains("aria-label=\"Ağrı &lt;test&gt;\"", svg);   // metin kodlanır (XSS yok)
        Assert.Contains("role=\"img\"", svg);
    }

    [Fact]
    public void Svg_SayilarKulturdenBagimsizNoktaliYazilir()
    {
        var onceki = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
        try
        {
            var svg = SvgGrafik.Cizgi("x", Noktalar(1.5, 2.25, 3), 0, 7, [0, 7], t => t.ToString()).ToString()!;
            Assert.DoesNotMatch(@"[ML]\d+,\d+,\d", svg);    // "M44,5,100" gibi virgüllü ondalık SVG'yi bozardı
            Assert.Matches(@"M\d+(\.\d)?,\d+(\.\d)? L", svg);
        }
        finally
        {
            CultureInfo.CurrentCulture = onceki;
        }
    }

    [Fact]
    public void Svg_Sutun_EksikGunGriCizgi_SifirCizilmez_GenislikEnCok24()
    {
        var svg = SvgGrafik.Sutun("Aktivite", Noktalar(30, null, 0, 60), 60, [0, 30, 60], t => t.ToString()).ToString()!;

        Assert.Equal(2, Say(svg, "class=\"seri-sutun\""));
        Assert.Equal(1, Say(svg, "class=\"eksik\""));
        foreach (Match m in Regex.Matches(svg, @"M([\d.]+),[\d.]+V[\d.]+Q[\d.]+,[\d.]+ [\d.]+,[\d.]+H([\d.]+)Q([\d.]+)"))
            Assert.True(double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) - double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) <= 24);
    }

    [Fact]
    public void Svg_YatayCubuk_DegerUctaVeIpucu()
    {
        var svg = SvgGrafik.YatayCubuk("Olaylar", [new("Kaçırılan hatırlatma", 3), new("Acil buton", 1)]).ToString()!;

        Assert.Equal(2, Say(svg, "class=\"seri-sutun\""));
        Assert.Contains("<title>Kaçırılan hatırlatma: 3</title>", svg);
        Assert.Contains(">3</text>", svg);
    }
}

/// <summary>Hafta 12 – veritabanıyla: ilk tepki zamanı, bildirim zamanı, saklama temizliği, rapor ve bildirim geçmişi servisi.</summary>
public class BakimRaporuVeriTestleri : IDisposable
{
    private readonly TestVeritabani _db = new();
    private static readonly DateTime Simdi = new(2026, 12, 17, 14, 0, 0);
    private readonly SabitSaat _saat = new(Simdi);
    private readonly OlayManager _olay;
    private readonly BildirimManager _bildirim;
    private readonly RaporManager _rapor;
    private readonly Yasli _yasli, _digerYasli;
    private readonly Bakici _elif, _selin, _baskasi;

    public BakimRaporuVeriTestleri()
    {
        var c = _db.Context;
        _olay = new OlayManager(new EfOlayRepository(c), new EfGenericRepository<YasliBakici>(c), _saat);
        _bildirim = new BildirimManager(new EfBildirimRepository(c), new EfBakiciRepository(c), new EfOlayRepository(c), new SahteBildirimKanali(),
            new SahteKonumServisi(), _saat, NullLogger<BildirimManager>.Instance);
        _rapor = new RaporManager(new EfYasliRepository(c), new EfGenericRepository<YasliBakici>(c), new EfAktiviteKaydiRepository(c),
            new EfOlayRepository(c), new EfBildirimRepository(c), _saat);

        _yasli = new Yasli { Ad = "Ayşe", Soyad = "Test", DogumTarihi = new DateOnly(1945, 1, 1) };
        _digerYasli = new Yasli { Ad = "Zeki", Soyad = "Başka", DogumTarihi = new DateOnly(1940, 1, 1) };
        _elif = new Bakici { Ad = "Elif", Soyad = "E", Eposta = "e@ornek.test", Telefon = "0", Rol = BakiciRolu.AileYakini, BildirimKonusu = "konu-elif-12345" };
        _selin = new Bakici { Ad = "Selin", Soyad = "S", Eposta = "s@ornek.test", Telefon = "0", Rol = BakiciRolu.ProfesyonelBakici, BildirimKonusu = "konu-selin-1234" };
        _baskasi = new Bakici { Ad = "Can", Soyad = "B", Eposta = "c@ornek.test", Telefon = "0", Rol = BakiciRolu.AileYakini, BildirimKonusu = "konu-can-123456" };
        c.AddRange(_yasli, _digerYasli, _elif, _selin, _baskasi,
            new YasliBakici { Yasli = _yasli, Bakici = _elif }, new YasliBakici { Yasli = _yasli, Bakici = _selin },
            new YasliBakici { Yasli = _digerYasli, Bakici = _baskasi });
        c.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private Olay OlayEkle(Yasli yasli, DateTime zaman, OlayTuru tur = OlayTuru.KacirilanHatirlatma)
    {
        var o = new Olay { Yasli = yasli, Tur = tur, Seviye = OlaySeviyesi.Yuksek, OlusmaZamani = zaman, BildirimPlanlandi = true };
        _db.Context.Olaylar.Add(o);
        _db.Context.SaveChanges();
        return o;
    }

    private Bildirim BildirimEkle(Olay olay, Bakici alici, DateTime zaman, BildirimDurumu durum, string? hata = null)
    {
        var b = new Bildirim { Olay = olay, Bakici = alici, OlusturmaTarihi = zaman, SonrakiDenemeZamani = zaman, Durum = durum, Hata = hata,
            GonderimZamani = durum == BildirimDurumu.Gonderildi ? zaman : null };
        _db.Context.Bildirimler.Add(b);
        _db.Context.SaveChanges();
        return b;
    }

    [Fact]
    public async Task IlkTepki_GordumdeYazilir_IkinciYakinDegistirmez_DogrudanCozmedeDeYazilir()
    {
        var o1 = OlayEkle(_yasli, Simdi.AddMinutes(-30));
        var o2 = OlayEkle(_yasli, Simdi.AddMinutes(-90));

        await _olay.GorulduIsaretleAsync(o1.Id, _elif.Id);
        _saat.IleriAl(TimeSpan.FromMinutes(10));
        await _olay.GorulduIsaretleAsync(o1.Id, _selin.Id);
        await _olay.CozulduIsaretleAsync(o2.Id, _selin.Id);

        _db.Context.ChangeTracker.Clear();
        Assert.Equal(Simdi, _db.Context.Olaylar.Find(o1.Id)!.GorulmeZamani);
        Assert.Equal(Simdi.AddMinutes(10), _db.Context.Olaylar.Find(o2.Id)!.GorulmeZamani);
    }

    [Fact]
    public void Veritabani_TepkiOlaydanOnceOlamaz()
    {
        var o = OlayEkle(_yasli, Simdi);
        o.GorulmeZamani = Simdi.AddMinutes(-1);

        Assert.ThrowsAny<Exception>(() => _db.Context.SaveChanges());      // CK_Olay_GorulmeZamani
    }

    [Fact]
    public async Task Bildirim_OlusturmaZamaniUygulamaSaatindenAlinir()
    {
        var olay = await _olay.AcilButonAsync(_yasli.Id);

        Assert.All(_db.Context.Bildirimler.Where(b => b.OlayId == olay.Id).ToList(), b => Assert.Equal(Simdi, b.OlusturmaTarihi));
    }

    [Fact]
    public async Task Temizlik_YalnizcaSuresiDolmusVeBitmisBildirimleriSiler()
    {
        var olay = OlayEkle(_yasli, Simdi.AddDays(-200));
        var eskiGiden = BildirimEkle(olay, _elif, Simdi.AddDays(-181), BildirimDurumu.Gonderildi);
        var eskiBasarisiz = BildirimEkle(olay, _selin, Simdi.AddDays(-181), BildirimDurumu.Basarisiz);
        var eskiBekleyen = BildirimEkle(olay, _elif, Simdi.AddDays(-181), BildirimDurumu.Bekliyor);
        var sinirda = BildirimEkle(olay, _selin, Simdi.AddDays(-180), BildirimDurumu.Gonderildi);

        Assert.Equal(2, await _bildirim.EskiBildirimleriTemizleAsync());

        var kalan = _db.Context.Bildirimler.Select(b => b.Id).ToList();
        Assert.Equal(new[] { eskiBekleyen.Id, sinirda.Id }.Order(), kalan.Order());
        Assert.NotNull(_db.Context.Olaylar.Find(olay.Id));                 // olay silinmez
    }

    [Fact]
    public async Task Rapor_SahiplikVeDonemDogrulanir()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _rapor.BakimRaporuAsync(_digerYasli.Id, 30, _elif.Id));
        await Assert.ThrowsAsync<ArgumentException>(() => _rapor.BakimRaporuAsync(_yasli.Id, 14, _elif.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _rapor.BakimRaporuAsync(9999, 30, null));
        Assert.Equal(["Ayşe"], (await _rapor.RaporYaslilariAsync(_elif.Id)).Select(y => y.Ad));
        Assert.Equal(2, (await _rapor.RaporYaslilariAsync(null)).Count);
    }

    [Fact]
    public async Task Rapor_VeritabanindanHesaplanir_OncekiDonemOlaylariAyrilir()
    {
        var c = _db.Context;
        var ilac = new Hatirlatma { Yasli = _yasli, Baslik = "Tansiyon", Tur = HatirlatmaTuru.Ilac, Saat = new TimeOnly(8, 0),
            Tekrar = TekrarTipi.Gunluk, BaslangicTarihi = new DateOnly(2026, 1, 1) };
        c.Hatirlatmalar.Add(ilac);
        var bas = new DateTime(2026, 12, 11);
        for (var g = 0; g < 7; g++)
            c.AktiviteKayitlari.Add(new AktiviteKaydi { Yasli = _yasli, Hatirlatma = ilac, Tur = AktiviteTuru.HatirlatmaOnayi,
                PlanlananZaman = bas.AddDays(g).AddHours(8), KayitZamani = bas.AddDays(g).AddHours(8).AddMinutes(5),
                Durum = g < 5 ? AktiviteDurumu.Tamamlandi : AktiviteDurumu.Kacirildi });
        c.AktiviteKayitlari.Add(new AktiviteKaydi { YasliId = _digerYasli.Id, Tur = AktiviteTuru.Aktivite, Kategori = AktiviteKategorisi.Yuruyus, KayitZamani = bas.AddHours(9), SureDakika = 300 });
        c.SaveChanges();
        var olay = OlayEkle(_yasli, bas.AddDays(2).AddHours(10));
        OlayEkle(_yasli, bas.AddDays(-3));                                    // önceki dönem
        OlayEkle(_digerYasli, bas.AddDays(1));                                // başka yaşlı
        await _olay.GorulduIsaretleAsync(olay.Id, _elif.Id);

        var r = await _rapor.BakimRaporuAsync(_yasli.Id, 7, _elif.Id);

        Assert.Equal(("Ayşe Test", 7, 5, 71.4), (r.AdSoyad, r.Bu.PlanlananDoz, r.Bu.AlinanDoz, r.Bu.IlacUyumuYuzde!.Value));
        Assert.Equal(0, r.Bu.AktiviteDakika);                                // başka yaşlının aktivitesi girmez
        Assert.Equal((1, 1), (r.Olaylar.Toplam, r.OncekiOlaySayisi));
        Assert.Equal(TimeSpan.FromDays(4).Add(TimeSpan.FromHours(4)).TotalMinutes, r.Olaylar.OrtancaTepkiDakika);
    }

    [Fact]
    public async Task BildirimGecmisi_SahiplikSuzgecVeSayfalama()
    {
        var olay = OlayEkle(_yasli, Simdi.AddDays(-3));
        var baskaOlay = OlayEkle(_digerYasli, Simdi.AddDays(-3));
        for (var i = 0; i < 55; i++)
            BildirimEkle(olay, _elif, Simdi.AddDays(-3).AddMinutes(i), BildirimDurumu.Gonderildi);
        BildirimEkle(olay, _selin, Simdi.AddDays(-1), BildirimDurumu.Basarisiz, "ntfy 500");
        BildirimEkle(baskaOlay, _baskasi, Simdi.AddDays(-1), BildirimDurumu.Gonderildi);

        var s1 = await _rapor.BildirimGecmisiAsync(new BildirimSorgusu(), 1, _elif.Id);
        Assert.Equal((56, 2, RaporManager.SayfaBoyutu), (s1.Toplam, s1.SayfaSayisi, s1.Kayitlar.Count));
        Assert.Equal(BildirimDurumu.Basarisiz, s1.Kayitlar[0].Durum);         // en yeni önce
        Assert.All(s1.Kayitlar, b => Assert.Equal(_yasli.Id, b.Olay.YasliId));
        Assert.Equal((2, 6), ((await _rapor.BildirimGecmisiAsync(new BildirimSorgusu(), 99, _elif.Id)) is var s9 ? (s9.Sayfa, s9.Kayitlar.Count) : default));

        Assert.Equal(57, (await _rapor.BildirimGecmisiAsync(new BildirimSorgusu(), 1, null)).Toplam);   // yönetici
        Assert.Equal(1, (await _rapor.BildirimGecmisiAsync(new BildirimSorgusu(Durum: BildirimDurumu.Basarisiz), 1, _elif.Id)).Toplam);
        Assert.Equal(1, (await _rapor.BildirimGecmisiAsync(new BildirimSorgusu(Baslangic: Simdi.AddDays(-2), Bitis: Simdi), 1, _elif.Id)).Toplam);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _rapor.BildirimGecmisiAsync(new BildirimSorgusu(YasliId: _digerYasli.Id), 1, _elif.Id));
        await Assert.ThrowsAsync<ArgumentException>(() => _rapor.BildirimGecmisiAsync(new BildirimSorgusu(Baslangic: Simdi, Bitis: Simdi), 1, _elif.Id));
        var (disa, kesildi) = await _rapor.BildirimleriDisaAktarAsync(new BildirimSorgusu(), _elif.Id);
        Assert.Equal((56, false), (disa.Count, kesildi));
    }

    // Hafta 13 – hata ayıklama raporundaki hata: (sayfa − 1) × 50 int'te taşıyıp negatif OFFSET oluyordu (SQL Server'da 500).
    [Theory]
    [InlineData(int.MaxValue)]
    [InlineData(int.MaxValue / RaporManager.SayfaBoyutu + 2)]   // taşmanın başladığı ilk sayfa numaralarından
    [InlineData(int.MinValue)]
    public async Task BildirimGecmisi_UcSayfaNumarasiTasmaz_SonVeyaIlkSayfaGosterilir(int sayfa)
    {
        var olay = OlayEkle(_yasli, Simdi.AddDays(-3));
        for (var i = 0; i < 55; i++)
            BildirimEkle(olay, _elif, Simdi.AddDays(-3).AddMinutes(i), BildirimDurumu.Gonderildi);

        var s = await _rapor.BildirimGecmisiAsync(new BildirimSorgusu(), sayfa, _elif.Id);

        Assert.Equal(sayfa > 0 ? (2, 5) : (1, 50), (s.Sayfa, s.Kayitlar.Count));
    }

    [Fact]
    public async Task Depo_NegatifAtlamayiReddeder_SqlServerGibi()
    {
        var depo = new EfBildirimRepository(_db.Context);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => depo.GetGecmisAsync(new BildirimSorgusu(), null, -100, 50));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => depo.GetGecmisAsync(new BildirimSorgusu(), null, 0, 0));
    }
}

/// <summary>Hafta 12 sayfaları: rapor, CSV, bildirim geçmişi (rol, sahiplik, doğrulama).</summary>
public class BakimRaporuSayfaTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public BakimRaporuSayfaTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Redirect, (await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola)).StatusCode);
        return istemci;
    }

    // Yetkisiz istek (Forbid) çerez kimlik doğrulamasında "Erişim engellendi" sayfasına yönlendirilir.
    private static void Engellendi(HttpResponseMessage yanit)
    {
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Contains("ErisimEngellendi", yanit.Headers.Location?.OriginalString ?? "");
    }

    private int YasliId(string ad) => _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == ad).Id);

    [Fact]
    public async Task Rapor_GrafiklerTabloVeGostergelerleAcilir()
    {
        var elif = await GirisliAsync("elif@ornek.test");

        var sayfa = WebUtility.HtmlDecode(await elif.GetStringAsync("/Rapor?Gun=7"));

        Assert.Contains("Ayşe Örnekoğlu · son 7 gün", sayfa);
        Assert.Contains("id=\"gostergeler\"", sayfa);
        Assert.Contains("<svg class=\"grafik\"", sayfa);
        Assert.Contains("Günlük değerleri tablo olarak göster", sayfa);
        Assert.DoesNotContain("Hasan", sayfa);                               // seçim listesinde yalnızca kendi yaşlısı
    }

    [Fact]
    public async Task Rapor_BaskasininYaslisi403_GecersizDonem400_Yasli403()
    {
        var elif = await GirisliAsync("elif@ornek.test");
        Engellendi(await elif.GetAsync($"/Rapor?YasliId={YasliId("Hasan")}"));
        Assert.Equal(HttpStatusCode.BadRequest, (await elif.GetAsync("/Rapor?Gun=14")).StatusCode);
        Engellendi(await elif.GetAsync($"/Rapor?handler=Csv&YasliId={YasliId("Hasan")}&Gun=30"));

        var ayse = await GirisliAsync("ayse@ornek.test");
        Assert.Contains("ErisimEngellendi", (await ayse.GetAsync("/Rapor")).Headers.Location?.OriginalString ?? "");
        Assert.Contains("ErisimEngellendi", (await ayse.GetAsync("/Bildirimler")).Headers.Location?.OriginalString ?? "");
    }

    [Fact]
    public async Task Rapor_CsvIndirilir()
    {
        var elif = await GirisliAsync("elif@ornek.test");

        var yanit = await elif.GetAsync($"/Rapor?handler=Csv&YasliId={YasliId("Ayşe")}&Gun=30");

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal("text/csv", yanit.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith($"bakim-raporu-{YasliId("Ayşe")}-30gun-", yanit.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        var bayt = await yanit.Content.ReadAsByteArrayAsync();
        Assert.Equal(Encoding.UTF8.GetPreamble(), bayt[..3]);
        Assert.Contains("Bakım raporu;Ayşe Örnekoğlu", Encoding.UTF8.GetString(bayt));
    }

    [Fact]
    public async Task BildirimGecmisi_YalnizcaKendiYaslilari_CsvVeDogrulama()
    {
        _fabrika.Sorgula(c =>
        {
            var ayseOlay = c.Olaylar.First(o => o.Yasli.Ad == "Ayşe");
            var hasanOlay = c.Olaylar.First(o => o.Yasli.Ad == "Hasan");
            var elif = c.Bakicilar.Single(b => b.Eposta == "elif@ornek.test");
            var murat = c.Bakicilar.Single(b => b.Eposta == "murat@ornek.test");
            c.Bildirimler.AddRange(
                new Bildirim { Olay = ayseOlay, Bakici = elif, Durum = BildirimDurumu.Basarisiz, Hata = "AYSE-BILDIRIM", OlusturmaTarihi = DateTime.Now },
                new Bildirim { Olay = hasanOlay, Bakici = murat, Durum = BildirimDurumu.Basarisiz, Hata = "HASAN-BILDIRIM", OlusturmaTarihi = DateTime.Now });
            return c.SaveChanges();
        });
        var elifIstemci = await GirisliAsync("elif@ornek.test");

        var sayfa = WebUtility.HtmlDecode(await elifIstemci.GetStringAsync("/Bildirimler"));
        Assert.Contains("AYSE-BILDIRIM", sayfa);
        Assert.DoesNotContain("HASAN-BILDIRIM", sayfa);

        var csv = await elifIstemci.GetStringAsync("/Bildirimler?handler=Csv&Durum=Basarisiz");
        Assert.Contains("AYSE-BILDIRIM", csv);
        Assert.DoesNotContain("HASAN-BILDIRIM", csv);

        Engellendi(await elifIstemci.GetAsync($"/Bildirimler?YasliId={YasliId("Hasan")}"));
        Assert.Contains("Süzgeçte geçersiz", WebUtility.HtmlDecode(await elifIstemci.GetStringAsync("/Bildirimler?Durum=abc")));
        Assert.Contains("Bitiş tarihi başlangıçtan sonra olmalı", WebUtility.HtmlDecode(
            await elifIstemci.GetStringAsync("/Bildirimler?Baslangic=2026-12-10&Bitis=2026-12-01")));

        var yonetici = await GirisliAsync("yonetici@ornek.test");
        Assert.Contains("HASAN-BILDIRIM", WebUtility.HtmlDecode(await yonetici.GetStringAsync("/Bildirimler")));
    }
}
