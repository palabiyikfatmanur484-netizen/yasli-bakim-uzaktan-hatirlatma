using YasliBakim.Business.Concrete;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

// Hafta 8: olay (alarm) yaşam döngüsü — acil buton, görüldü, çözüldü ve bakıcı sahipliği.
public class OlayTestleri : IDisposable
{
    private readonly TestVeritabani _db = new();
    private static readonly DateTime Bugun1000 = DateTime.Today.AddHours(10);
    private readonly SabitSaat _saat = new(Bugun1000);
    private readonly OlayManager _olay;
    private readonly int _yasliId;
    private readonly int _bakiciId;
    private readonly int _yabanciBakiciId;

    public OlayTestleri()
    {
        var c = _db.Context;
        _olay = new OlayManager(new EfOlayRepository(c), new EfGenericRepository<YasliBakici>(c), _saat);

        var yasli = new Yasli { Ad = "Test", Soyad = "Yaşlı", DogumTarihi = new DateOnly(1945, 1, 1) };
        var bakici = new Bakici { Ad = "B", Soyad = "Atanmış", Eposta = "b1@ornek.test", Telefon = "0", Rol = BakiciRolu.AileYakini };
        var yabanci = new Bakici { Ad = "B", Soyad = "Yabancı", Eposta = "b2@ornek.test", Telefon = "0", Rol = BakiciRolu.ProfesyonelBakici };
        c.AddRange(yasli, bakici, yabanci, new YasliBakici { Yasli = yasli, Bakici = bakici, BirincilSorumluMu = true });
        c.SaveChanges();
        (_yasliId, _bakiciId, _yabanciBakiciId) = (yasli.Id, bakici.Id, yabanci.Id);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task AcilButon_KritikOlayAcar_ZamaniUygulamaSaatindenGelir()
    {
        var olay = await _olay.AcilButonAsync(_yasliId);

        Assert.Equal((OlayTuru.AcilButon, OlaySeviyesi.Kritik, OlayDurumu.Acik), (olay.Tur, olay.Seviye, olay.Durum));
        Assert.Equal(Bugun1000, olay.OlusmaZamani);
    }

    [Fact]
    public async Task AcilButon_BesDakikaIcindeTekrarBasilirsaAyniOlayDoner()
    {
        var ilk = await _olay.AcilButonAsync(_yasliId);
        _saat.IleriAl(TimeSpan.FromMinutes(4));

        var ikinci = await _olay.AcilButonAsync(_yasliId);

        Assert.Equal(ilk.Id, ikinci.Id);
        Assert.Single(await _olay.AcikOlaylarAsync());
    }

    [Fact]
    public async Task AcilButon_BesDakikaSonraVeyaCozulduktenSonraYeniOlayAcar()
    {
        var ilk = await _olay.AcilButonAsync(_yasliId);
        _saat.IleriAl(TimeSpan.FromMinutes(6));
        var sonra = await _olay.AcilButonAsync(_yasliId);
        Assert.NotEqual(ilk.Id, sonra.Id);

        await _olay.CozulduIsaretleAsync(sonra.Id, _bakiciId);
        _saat.IleriAl(TimeSpan.FromMinutes(1));
        var cozulduktenSonra = await _olay.AcilButonAsync(_yasliId);
        Assert.NotEqual(sonra.Id, cozulduktenSonra.Id);
    }

    [Fact]
    public async Task Goruldu_IlgilenenBakiciyiYazar_SonraCozulur()
    {
        var olay = await _olay.AcilButonAsync(_yasliId);

        await _olay.GorulduIsaretleAsync(olay.Id, _bakiciId);
        Assert.Equal((OlayDurumu.Goruldu, _bakiciId), (olay.Durum, olay.IlgilenenBakiciId));
        Assert.Single(await _olay.AcikOlaylarAsync());          // görüldü hâlâ açık sayılır

        _saat.IleriAl(TimeSpan.FromMinutes(15));
        await _olay.CozulduIsaretleAsync(olay.Id, _bakiciId);
        Assert.Equal((OlayDurumu.Cozuldu, Bugun1000.AddMinutes(15)), (olay.Durum, olay.CozulmeZamani));
        Assert.Empty(await _olay.AcikOlaylarAsync());
    }

    [Fact]
    public async Task AtanmamisBakici_OlayiIsaretleyemez()
    {
        var olay = await _olay.AcilButonAsync(_yasliId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _olay.GorulduIsaretleAsync(olay.Id, _yabanciBakiciId));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _olay.CozulduIsaretleAsync(olay.Id, _yabanciBakiciId));
        Assert.Equal(OlayDurumu.Acik, olay.Durum);
    }

    [Fact]
    public async Task CozulmusOlay_TekrarCozulmezVeGorulduYapilamaz()
    {
        var olay = await _olay.AcilButonAsync(_yasliId);
        await _olay.CozulduIsaretleAsync(olay.Id, _bakiciId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _olay.CozulduIsaretleAsync(olay.Id, _bakiciId));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _olay.GorulduIsaretleAsync(olay.Id, _bakiciId));
    }

    [Fact]
    public async Task OlmayanOlay_BulunamadiHatasiVerir()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _olay.CozulduIsaretleAsync(9999, _bakiciId));
    }

    // ---------- Hafta 9: toplu kapatma ve filtre ----------

    private Olay OlayEkle(int yasliId, OlayTuru tur, OlaySeviyesi seviye)
    {
        var olay = new Olay { YasliId = yasliId, Tur = tur, Seviye = seviye, Aciklama = "test", OlusmaZamani = Bugun1000 };
        _db.Context.Olaylar.Add(olay);
        _db.Context.SaveChanges();
        return olay;
    }

    private int BaskaYasliEkle()
    {
        var y = new Yasli { Ad = "Başka", Soyad = "Yaşlı", DogumTarihi = new DateOnly(1945, 1, 1) };
        _db.Context.Yaslilar.Add(y);
        _db.Context.SaveChanges();
        return y.Id;
    }

    [Fact]
    public async Task TopluCoz_SecilenleriTekSeferdeKapatir_ZatenCozulmusuAtlar()
    {
        var a = OlayEkle(_yasliId, OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Yuksek);
        var b = OlayEkle(_yasliId, OlayTuru.Sessizlik, OlaySeviyesi.Yuksek);
        var c = OlayEkle(_yasliId, OlayTuru.Anomali, OlaySeviyesi.Orta);
        await _olay.CozulduIsaretleAsync(c.Id, _bakiciId);
        _saat.IleriAl(TimeSpan.FromMinutes(30));

        var sayi = await _olay.TopluCozAsync([a.Id, b.Id, c.Id, a.Id], _bakiciId);   // tekrar eden Id bir kez sayılır

        Assert.Equal(2, sayi);
        Assert.All(new[] { a, b }, o => Assert.Equal((OlayDurumu.Cozuldu, _bakiciId, Bugun1000.AddMinutes(30)),
            (o.Durum, o.IlgilenenBakiciId, o.CozulmeZamani)));
        Assert.Equal(Bugun1000, c.CozulmeZamani);                          // önceden çözülmüş olanın zamanı değişmez
    }

    [Fact]
    public async Task TopluCoz_BirOlayBileAtanmamisYasliyaAitseHicbiriKapanmaz()
    {
        var kendi = OlayEkle(_yasliId, OlayTuru.KacirilanHatirlatma, OlaySeviyesi.Yuksek);
        var yabanci = OlayEkle(BaskaYasliEkle(), OlayTuru.AcilButon, OlaySeviyesi.Kritik);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _olay.TopluCozAsync([kendi.Id, yabanci.Id], _bakiciId));

        Assert.Equal((OlayDurumu.Acik, OlayDurumu.Acik), (kendi.Durum, yabanci.Durum));
    }

    [Fact]
    public async Task TopluCoz_BosListeSinirAsimiVeOlmayanOlayReddedilir()
    {
        var olay = OlayEkle(_yasliId, OlayTuru.Anomali, OlaySeviyesi.Orta);

        await Assert.ThrowsAsync<ArgumentException>(() => _olay.TopluCozAsync([], _bakiciId));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _olay.TopluCozAsync(Enumerable.Range(1, YasliBakim.Business.Kurallar.AnomaliKurallari.TopluKapatmaSiniri + 1).ToList(), _bakiciId));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _olay.TopluCozAsync([olay.Id, 9999], _bakiciId));
        Assert.Equal(OlayDurumu.Acik, olay.Durum);
    }

    [Fact]
    public async Task AcikOlaylar_TurSeviyeVeYasliFiltresi_SahiplikFiltresininUstuneEklenir()
    {
        var baskaYasliId = BaskaYasliEkle();
        OlayEkle(_yasliId, OlayTuru.Sessizlik, OlaySeviyesi.Yuksek);
        OlayEkle(_yasliId, OlayTuru.Anomali, OlaySeviyesi.Orta);
        OlayEkle(_yasliId, OlayTuru.AcilButon, OlaySeviyesi.Kritik);
        OlayEkle(baskaYasliId, OlayTuru.Sessizlik, OlaySeviyesi.Yuksek);

        Assert.Equal(2, (await _olay.AcikOlaylarAsync(tur: OlayTuru.Sessizlik)).Count);                        // yönetici: hepsi
        Assert.Single(await _olay.AcikOlaylarAsync(_bakiciId, tur: OlayTuru.Sessizlik));                        // bakıcı: yalnızca kendi yaşlısı
        Assert.Equal(2, (await _olay.AcikOlaylarAsync(_bakiciId, enAzSeviye: OlaySeviyesi.Yuksek)).Count);     // Yüksek + Kritik
        Assert.Equal(3, (await _olay.AcikOlaylarAsync(_bakiciId, yasliId: _yasliId)).Count);
        Assert.Empty(await _olay.AcikOlaylarAsync(_bakiciId, yasliId: baskaYasliId));                           // adres çubuğuyla başkasının yaşlısı: boş
    }
}
