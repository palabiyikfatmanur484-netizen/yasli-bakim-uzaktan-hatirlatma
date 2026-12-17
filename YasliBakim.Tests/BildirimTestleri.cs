using Microsoft.Extensions.Logging.Abstractions;
using YasliBakim.Business.Concrete;
using YasliBakim.Business.Entegrasyon;
using YasliBakim.Business.Kurallar;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

// Hafta 9: konum + yakınlara harici bildirim (giden kutusu, yeniden deneme, kalıcı/geçici hata, konum yedekleri).
public class BildirimTestleri : IDisposable
{
    private readonly TestVeritabani _db = new();
    private static readonly DateTime Bugun1000 = DateTime.Today.AddHours(10);
    private readonly SabitSaat _saat = new(Bugun1000);
    private readonly SahteBildirimKanali _kanal = new();
    private readonly SahteKonumServisi _konum = new();
    private readonly OlayManager _olay;
    private readonly BildirimManager _bildirim;
    private readonly Yasli _yasli;
    private readonly Bakici _konulu;
    private readonly Bakici _konusuz;

    public BildirimTestleri()
    {
        var c = _db.Context;
        _olay = new OlayManager(new EfOlayRepository(c), new EfGenericRepository<YasliBakici>(c), _saat);
        _bildirim = new BildirimManager(new EfBildirimRepository(c), new EfBakiciRepository(c), new EfOlayRepository(c), _kanal, _konum, _saat,
            NullLogger<BildirimManager>.Instance);

        _yasli = new Yasli { Ad = "Ayşe", Soyad = "Test", DogumTarihi = new DateOnly(1945, 1, 1), Telefon = "0500 000 00 01", Adres = "Kayıtlı Sk. No:5" };
        _konulu = new Bakici { Ad = "Elif", Soyad = "Yakın", Eposta = "e@ornek.test", Telefon = "0", Rol = BakiciRolu.AileYakini, BildirimKonusu = "yakin-elif-7f3k9q" };
        _konusuz = new Bakici { Ad = "Selin", Soyad = "Bakıcı", Eposta = "s@ornek.test", Telefon = "0", Rol = BakiciRolu.ProfesyonelBakici };
        var atanmamis = new Bakici { Ad = "X", Soyad = "Atanmamış", Eposta = "x@ornek.test", Telefon = "0", Rol = BakiciRolu.AileYakini, BildirimKonusu = "atanmamis-konu-1" };
        c.AddRange(_yasli, _konulu, _konusuz, atanmamis,
            new YasliBakici { Yasli = _yasli, Bakici = _konulu, BirincilSorumluMu = true },
            new YasliBakici { Yasli = _yasli, Bakici = _konusuz });
        c.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private List<Bildirim> Bildirimler() => _db.Context.Bildirimler.OrderBy(b => b.Id).ToList();
    private Bildirim KonuluBildirim() => Bildirimler().Single(b => b.BakiciId == _konulu.Id);

    // ---------- Olay → giden kutusu ----------

    [Fact]
    public async Task AcilButon_YalnizcaAtanmisYakinlarIcinBekleyenBildirimYazar()
    {
        var olay = await _olay.AcilButonAsync(_yasli.Id, konum: new KonumBilgisi(39.92077, 32.85411, 25));

        var liste = Bildirimler();
        Assert.Equal(new[] { _konulu.Id, _konusuz.Id }.Order(), liste.Select(b => b.BakiciId!.Value).Order());
        Assert.All(liste, b => Assert.Equal((olay.Id, BildirimDurumu.Bekliyor, Bugun1000), (b.OlayId, b.Durum, b.SonrakiDenemeZamani)));
        Assert.Equal((39.92077, 32.85411, 25.0), (olay.Enlem, olay.Boylam, olay.KonumDogrulugu));
        Assert.Empty(_kanal.Gonderilenler);     // istek harici servisi beklemez; gönderim arka planda
    }

    [Theory]
    [InlineData(91, 30)]
    [InlineData(39, 181)]
    [InlineData(0, 0)]                           // "0,0" çoğunlukla cihaz hatasıdır (Gine Körfezi)
    public async Task GecersizKonum_AtilirAmaAlarmYineAcilir(double enlem, double boylam)
    {
        var olay = await _olay.AcilButonAsync(_yasli.Id, konum: new KonumBilgisi(enlem, boylam));

        Assert.Equal(OlaySeviyesi.Kritik, olay.Seviye);
        Assert.False(olay.KonumVarMi);
    }

    [Fact]
    public async Task IkinciBasis_YeniOlayAcmaz_AmaIlkindeOlmayanKonumuEkler()
    {
        var ilk = await _olay.AcilButonAsync(_yasli.Id);
        _saat.IleriAl(TimeSpan.FromMinutes(1));
        var ikinci = await _olay.AcilButonAsync(_yasli.Id, konum: new KonumBilgisi(41.0082, 28.9784));

        Assert.Equal(ilk.Id, ikinci.Id);
        Assert.True(ilk.KonumVarMi);
        Assert.Equal(2, Bildirimler().Count);    // ikinci basış yakınlara ikinci bildirim göndermez
    }

    // ---------- Gönderim ----------

    [Fact]
    public async Task Gonderim_BasariliysaGonderildi_KonusuOlmayanAtlanir()
    {
        await _olay.AcilButonAsync(_yasli.Id, konum: new KonumBilgisi(39.92077, 32.85411));

        Assert.Equal(2, await _bildirim.BekleyenleriGonderAsync());

        var gonderilen = KonuluBildirim();
        Assert.Equal((BildirimDurumu.Gonderildi, 1, "sahte-id", Bugun1000), (gonderilen.Durum, gonderilen.DenemeSayisi, gonderilen.HariciId, gonderilen.GonderimZamani));
        var atlanan = Bildirimler().Single(b => b.BakiciId == _konusuz.Id);
        Assert.Equal(BildirimDurumu.Atlandi, atlanan.Durum);
        Assert.Contains("konusu tanımlı değil", atlanan.Hata);

        var mesaj = Assert.Single(_kanal.Gonderilenler);
        Assert.Equal(("yakin-elif-7f3k9q", "ACİL: Ayşe Test", 5), (mesaj.Konu, mesaj.Baslik, mesaj.Oncelik));
        Assert.Contains("Örnek Mah. Deneme Sk. No:1, Ankara", mesaj.Metin);           // ters kodlanan adres
        Assert.Contains("0500 000 00 01", mesaj.Metin);
        Assert.StartsWith("https://www.openstreetmap.org/?mlat=39.92077&mlon=32.85411", mesaj.TiklamaAdresi);

        Assert.Equal(0, await _bildirim.BekleyenleriGonderAsync());                    // ikinci turda gidecek bir şey yok
    }

    [Fact]
    public async Task AdresBulunamazsa_KoordinatGider_KonumYoksaKayitliAdresGider()
    {
        _konum.Adres = null;
        await _olay.AcilButonAsync(_yasli.Id, konum: new KonumBilgisi(39.92077, 32.85411, 4000));
        await _bildirim.BekleyenleriGonderAsync();
        Assert.Contains("Konum: 39.92077, 32.85411 (yaklaşık)", _kanal.Gonderilenler.Single().Metin);

        // Konumsuz (izin verilmedi): yakın yine nereye gideceğini bilsin diye kayıtlı ev adresi yazılır.
        _saat.IleriAl(TimeSpan.FromMinutes(10));
        var konumsuz = await _olay.AcilButonAsync(_yasli.Id);
        await _bildirim.BekleyenleriGonderAsync();
        Assert.Contains("Konum: alınamadı; kayıtlı adres: Kayıtlı Sk. No:5", _kanal.Gonderilenler[1].Metin);
        Assert.Null(_kanal.Gonderilenler[1].TiklamaAdresi);
        Assert.Equal(1, _konum.CagriSayisi);       // konumsuz olayda adres servisi hiç çağrılmaz
        Assert.False(konumsuz.KonumVarMi);
    }

    [Fact]
    public async Task HicbirYakinaGonderilmese_DeAdresBulunur()
    {
        // Canlı denemede bulunan hata: adres yalnızca gönderimden hemen önce soruluyordu; kimsenin konusu yoksa
        // panelde de adres görünmüyordu.
        _konulu.BildirimKonusu = null;
        _db.Context.SaveChanges();
        var olay = await _olay.AcilButonAsync(_yasli.Id, konum: new KonumBilgisi(39.92077, 32.85411));

        await _bildirim.BekleyenleriGonderAsync();

        Assert.All(Bildirimler(), b => Assert.Equal(BildirimDurumu.Atlandi, b.Durum));
        Assert.Equal("Örnek Mah. Deneme Sk. No:1, Ankara", olay.Adres);
        Assert.Equal(1, _konum.CagriSayisi);
    }

    [Fact]
    public async Task GeciciHata_KatlanarakArtanBeklemeyleYenidenDenenir_UcuncudeVazgecilir()
    {
        _kanal.Sonuc = _ => GonderimSonucu.Gecici("Zaman aşımı (10 sn).");
        await _olay.AcilButonAsync(_yasli.Id);

        await _bildirim.BekleyenleriGonderAsync();
        var b = KonuluBildirim();
        Assert.Equal((BildirimDurumu.Bekliyor, 1, Bugun1000.AddSeconds(30)), (b.Durum, b.DenemeSayisi, b.SonrakiDenemeZamani));

        await _bildirim.BekleyenleriGonderAsync();                    // zamanı gelmedi: denenmez
        Assert.Single(_kanal.Gonderilenler);

        _saat.IleriAl(TimeSpan.FromSeconds(30));
        await _bildirim.BekleyenleriGonderAsync();
        Assert.Equal((2, Bugun1000.AddSeconds(30 + 60)), (KonuluBildirim().DenemeSayisi, KonuluBildirim().SonrakiDenemeZamani));

        _saat.IleriAl(TimeSpan.FromSeconds(60));
        await _bildirim.BekleyenleriGonderAsync();
        Assert.Equal((BildirimDurumu.Basarisiz, 3, "Zaman aşımı (10 sn)."), (KonuluBildirim().Durum, KonuluBildirim().DenemeSayisi, KonuluBildirim().Hata));
        Assert.Equal(3, _kanal.Gonderilenler.Count);
    }

    [Fact]
    public async Task GeciciHata_ServisinIstedigiBeklemeyeUyulur()
    {
        _kanal.Sonuc = _ => GonderimSonucu.Gecici("HTTP 429", TimeSpan.FromMinutes(2));
        await _olay.AcilButonAsync(_yasli.Id);

        await _bildirim.BekleyenleriGonderAsync();

        Assert.Equal(Bugun1000.AddMinutes(2), KonuluBildirim().SonrakiDenemeZamani);
    }

    [Fact]
    public async Task KaliciHata_TekrarDenenmez()
    {
        _kanal.Sonuc = _ => GonderimSonucu.Kalici("HTTP 403: forbidden");
        await _olay.AcilButonAsync(_yasli.Id);

        await _bildirim.BekleyenleriGonderAsync();

        Assert.Equal((BildirimDurumu.Basarisiz, 1, "HTTP 403: forbidden"), (KonuluBildirim().Durum, KonuluBildirim().DenemeSayisi, KonuluBildirim().Hata));
    }

    // ---------- Ayarlar ----------

    [Theory]
    [InlineData("kisa")]                         // 8 karakterden kısa: tahmin edilebilir
    [InlineData("bosluk var konu")]
    [InlineData("türkçe-karakter")]
    public async Task GecersizKonu_Reddedilir(string konu)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _bildirim.KonuGuncelleAsync(_konusuz.Id, konu));
        Assert.Null(_konusuz.BildirimKonusu);
    }

    [Fact]
    public async Task KonuKaydedilir_BosBirakilincaKapanir_TestBildirimiKanalaGider()
    {
        Assert.False((await _bildirim.TestGonderAsync(_konusuz.Id)).Basarili);

        await _bildirim.KonuGuncelleAsync(_konusuz.Id, "  selin-bakici-42  ");
        Assert.Equal("selin-bakici-42", await _bildirim.KonuGetirAsync(_konusuz.Id));
        Assert.True((await _bildirim.TestGonderAsync(_konusuz.Id)).Basarili);
        Assert.Equal("selin-bakici-42", _kanal.Gonderilenler.Single().Konu);

        await _bildirim.KonuGuncelleAsync(_konusuz.Id, "");
        Assert.Null(await _bildirim.KonuGetirAsync(_konusuz.Id));
    }

    [Fact]
    public async Task BakiciSilinince_BildirimGecmisiKalir_AliciBosalir()
    {
        await _olay.AcilButonAsync(_yasli.Id);
        var c = _db.Context;
        var bakiciManager = new BakiciManager(new EfBakiciRepository(c), new EfGenericRepository<YasliBakici>(c), new EfYasliRepository(c));

        await bakiciManager.SilAsync(_konulu.Id);

        Assert.Equal(2, Bildirimler().Count);
        Assert.Single(Bildirimler(), b => b.BakiciId is null);
    }

    [Fact]
    public void HaritaAdresi_TurkceKulturdeDeNoktaKullanir()
    {
        var onceki = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
        try
        {
            Assert.Equal("https://www.openstreetmap.org/?mlat=39.92&mlon=32.85#map=17/39.92/32.85", BildirimKurallari.HaritaAdresi(39.92, 32.85));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = onceki;
        }
    }
}
