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
}
