using System.Net;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using YasliBakim.Business.Abstract;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Entities.Concrete;
using yaslibakimapp.Servisler;

namespace YasliBakim.Tests;

/// <summary>
/// Hafta 13 – sınır ve hata senaryoları: kullanıcıdan gelen uç değerler (çok büyük sayfa numarası, takvimin son günü,
/// olmayan kayıt, bozuk sayı) ve arka plan servislerinin bir turdaki hatadan sonra çalışmaya devam etmesi.
/// </summary>
public class SinirVeHataSayfaTestleri : IClassFixture<UygulamaFabrikasi>
{
    private readonly UygulamaFabrikasi _fabrika;

    public SinirVeHataSayfaTestleri(UygulamaFabrikasi fabrika)
    {
        _fabrika = fabrika;
    }

    private async Task<HttpClient> GirisliAsync(string eposta)
    {
        var istemci = _fabrika.IstemciOlustur();
        Assert.Equal(HttpStatusCode.Redirect, (await _fabrika.GirisYapAsync(istemci, eposta, OrnekVeri.DemoParola)).StatusCode);
        return istemci;
    }

    [Theory]
    [InlineData("/Bildirimler?Sayfa=2147483647")]          // int.MaxValue: (sayfa − 1) × 50 taşmamalı
    [InlineData("/Bildirimler?Sayfa=-5")]
    [InlineData("/Bildirimler?Sayfa=0")]
    [InlineData("/Bildirimler?Sayfa=abc")]
    [InlineData("/Bildirimler?Bitis=9999-12-31")]          // takvimin son günü: "bitiş + 1 gün" taşmamalı
    [InlineData("/Bildirimler?Baslangic=0001-01-01")]
    [InlineData("/Bildirimler?Baslangic=2026-13-45")]      // geçersiz tarih
    [InlineData("/Rapor?YasliId=abc")]
    [InlineData("/Rapor?Gun=2147483647")]
    public async Task UcDegerler_SunucuHatasiVermez(string adres)
    {
        var yonetici = await GirisliAsync("yonetici@ornek.test");

        var yanit = await yonetici.GetAsync(adres);

        Assert.True((int)yanit.StatusCode < 500, $"{adres} → {(int)yanit.StatusCode}");
    }

    [Fact]
    public async Task BuyukSayfaNumarasi_SonSayfayiGosterir()
    {
        var yonetici = await GirisliAsync("yonetici@ornek.test");

        var sayfa = WebUtility.HtmlDecode(await yonetici.GetStringAsync("/Bildirimler?Sayfa=2147483647"));

        Assert.Contains("id=\"bildirim-sayisi\"", sayfa);
    }

    [Fact]
    public async Task TakviminSonGunu_BitisOlarakKabulEdilir()
    {
        var yonetici = await GirisliAsync("yonetici@ornek.test");

        var sayfa = WebUtility.HtmlDecode(await yonetici.GetStringAsync("/Bildirimler?Baslangic=2000-01-01&Bitis=9999-12-31"));

        Assert.Contains("id=\"bildirim-sayisi\"", sayfa);
        Assert.Equal(HttpStatusCode.OK, (await yonetici.GetAsync("/Bildirimler?handler=Csv&Bitis=9999-12-31")).StatusCode);
    }

    [Theory]
    [InlineData("Bitis=0001-01-01")]                       // "bitiş − 6 gün" takvimin başından taşmamalı
    [InlineData("Baslangic=0001-01-01&Bitis=0001-01-03")]
    [InlineData("Baslangic=0001-01-01&Bitis=9999-12-31")]
    [InlineData("Bitis=9999-12-31")]
    [InlineData("Tur=99")]
    public async Task AktiviteGecmisi_UcTarihlerdeSunucuHatasiVermez(string sorgu)
    {
        var selin = await GirisliAsync("selin@ornek.test");
        var fatmaId = _fabrika.Sorgula(c => c.Yaslilar.Single(y => y.Ad == "Fatma").Id);

        var yanit = await selin.GetAsync($"/Aktiviteler/Gecmis?yasliId={fatmaId}&{sorgu}");

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
    }

    [Fact]
    public async Task OlmayanYasli_404()
    {
        var yonetici = await GirisliAsync("yonetici@ornek.test");

        Assert.Equal(HttpStatusCode.NotFound, (await yonetici.GetAsync("/Rapor?YasliId=999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yonetici.GetAsync("/Rapor?handler=Csv&YasliId=999999&Gun=7")).StatusCode);
    }
}

/// <summary>Hafta 13 – kapsam ölçümünde hiç çalışmadığı görülen kodlar: arka plan servisleri ve kullanılmayan arama.</summary>
public class ArkaPlanServisTestleri
{
    // Arayüzün her metodunu sayan ve istenirse hata fırlatan genel sahte (DispatchProxy): beş servis için ayrı sahte yazmadan.
    public class SayanSahte<T> : DispatchProxy where T : class
    {
        public int Cagri;
        public bool HataVer;
        public readonly TaskCompletionSource Cagrildi = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public static (T Nesne, SayanSahte<T> Sahte) Olustur(bool hataVer)
        {
            var nesne = Create<T, SayanSahte<T>>();
            var sahte = (SayanSahte<T>)(object)nesne;
            sahte.HataVer = hataVer;
            return (nesne, sahte);
        }

        protected override object? Invoke(MethodInfo? yontem, object?[]? argumanlar)
        {
            Interlocked.Increment(ref Cagri);
            Cagrildi.TrySetResult();
            if (HataVer)
                throw new InvalidOperationException("Sahte tur hatası");
            var donus = yontem!.ReturnType;
            if (donus == typeof(Task)) return Task.CompletedTask;
            if (donus.IsGenericType && donus.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var deger = donus.GenericTypeArguments[0].IsValueType ? Activator.CreateInstance(donus.GenericTypeArguments[0]) : null;
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(donus.GenericTypeArguments[0]).Invoke(null, [deger]);
            }
            return null;
        }
    }

    private sealed class KayitTutanLogger<T> : ILogger<T>
    {
        public readonly List<(LogLevel Duzey, Exception? Hata)> Kayitlar = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (Kayitlar) Kayitlar.Add((logLevel, exception));
        }
    }

    private static async Task TurCalistirAsync<TServis, TBagimlilik>(bool hataVer, Func<IServiceScopeFactory, ILogger<TServis>, TServis> olustur)
        where TServis : BackgroundService where TBagimlilik : class
    {
        var (nesne, sahte) = SayanSahte<TBagimlilik>.Olustur(hataVer);
        var saglayici = new ServiceCollection().AddScoped(_ => nesne).BuildServiceProvider();
        var logger = new KayitTutanLogger<TServis>();
        var servis = olustur(saglayici.GetRequiredService<IServiceScopeFactory>(), logger);

        await servis.StartAsync(CancellationToken.None);
        await sahte.Cagrildi.Task.WaitAsync(TimeSpan.FromSeconds(10));      // açılışta ilk tur hemen çalışır
        await Task.Delay(50);
        Assert.False(servis.ExecuteTask!.IsCompleted, "Servis ilk turdan sonra durmamalı (bir sonraki turu beklemeli).");
        await servis.StopAsync(CancellationToken.None);                       // iptal temiz biter, istisna sızmaz

        Assert.True(sahte.Cagri >= 1);
        if (hataVer)
            Assert.Contains(logger.Kayitlar, k => k.Duzey == LogLevel.Error && k.Hata is InvalidOperationException);
        else
            Assert.DoesNotContain(logger.Kayitlar, k => k.Duzey >= LogLevel.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ArkaPlanServisleri_TurHatasindaCokmezVeGunlugeYazar(bool hataVer)
    {
        await TurCalistirAsync<BildirimGondericiServisi, IBildirimService>(hataVer, (f, l) => new(f, l));
        await TurCalistirAsync<BildirimTemizlikServisi, IBildirimService>(hataVer, (f, l) => new(f, l));
        await TurCalistirAsync<SessizlikKontrolServisi, IAnomaliService>(hataVer, (f, l) => new(f, l));
        await TurCalistirAsync<AktiviteAnalizServisi, IAktiviteAnalizService>(hataVer, (f, l) => new(f, l));
        await TurCalistirAsync<KacirilanHatirlatmaServisi, IHatirlatmaTakipService>(hataVer, (f, l) => new(f, l));
    }

    [Fact]
    public async Task YasliArama_AdVeSoyaddaArar_BoslukKirpilir()
    {
        using var db = new TestVeritabani();
        db.Context.Yaslilar.AddRange(
            new Yasli { Ad = "Ayşe", Soyad = "Yılmaz", DogumTarihi = new DateOnly(1945, 1, 1) },
            new Yasli { Ad = "Mehmet", Soyad = "Aydın", DogumTarihi = new DateOnly(1940, 1, 1) });
        db.Context.SaveChanges();
        var servis = new YasliBakim.Business.Concrete.YasliManager(new EfYasliRepository(db.Context));

        Assert.Equal(["Ayşe"], (await servis.AraAsync("  Ayş ")).Select(y => y.Ad));
        Assert.Equal(["Mehmet"], (await servis.AraAsync("Aydın")).Select(y => y.Ad));
        Assert.Empty(await servis.AraAsync("Zeynep"));
    }
}
