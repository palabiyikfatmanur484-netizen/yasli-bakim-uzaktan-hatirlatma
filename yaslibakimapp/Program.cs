using YasliBakim.Business.YapayZeka;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using YasliBakim.Business.Abstract;
using YasliBakim.Business.Concrete;
using YasliBakim.Business.Guvenlik;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.DataAccess.Context;
using YasliBakim.DataAccess.Seed;
using YasliBakim.Business.Entegrasyon;
using yaslibakimapp.Entegrasyon;
using yaslibakimapp.Guvenlik;
using yaslibakimapp;
using yaslibakimapp.Servisler;

// Uygulama yalnızca Türkçe: sunucunun dilinden bağımsız tr-TR biçimlendirme (Hafta 14, ayrıntı Kultur.cs).
Kultur.VarsayilaniAyarla();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Kimlik doğrulama: şifreli + imzalı oturum çerezi
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Hesap/Giris";
        options.LogoutPath = "/Hesap/Cikis";
        options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

        // Oturum 30 dk işlem yapılmazsa biter; her istekte süre yenilenir.
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;

        options.Cookie.Name = "YasliBakim.Oturum";
        options.Cookie.HttpOnly = true;                       // JavaScript çereze erişemez (XSS ile çalınamaz)
        options.Cookie.SameSite = SameSiteMode.Lax;           // Başka siteden gelen POST'larda gönderilmez (CSRF)
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest                // geliştirmede http://localhost için
            : CookieSecurePolicy.Always;                      // canlıda yalnızca HTTPS

        options.Events.OnValidatePrincipal = OturumDogrulayici.DogrulaAsync;
    });

// Yetkilendirme: varsayılan olarak her sayfa giriş ister; herkese açık sayfalar [AllowAnonymous] ile işaretlenir.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Veri katmanı. Bağlantı dizesi yoksa uygulama hemen ve anlaşılır bir mesajla durur; ilk istekte gizemli bir 500 vermez.
// Canlıda appsettings.Production.json bunu bilerek boş bırakır: değer ortam değişkeninden gelmelidir (docs/Kurulum.md).
var baglantiDizesi = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(baglantiDizesi))
    throw new InvalidOperationException(
        "Veritabanı bağlantı dizesi ayarlı değil. ConnectionStrings__DefaultConnection ortam değişkenini tanımlayın.");
builder.Services.AddDbContext<YasliBakimDbContext>(options => options.UseSqlServer(baglantiDizesi));
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(EfGenericRepository<>));
builder.Services.AddScoped<IYasliRepository, EfYasliRepository>();
builder.Services.AddScoped<IBakiciRepository, EfBakiciRepository>();
builder.Services.AddScoped<IHatirlatmaRepository, EfHatirlatmaRepository>();
builder.Services.AddScoped<IAktiviteKaydiRepository, EfAktiviteKaydiRepository>();
builder.Services.AddScoped<IOlayRepository, EfOlayRepository>();
builder.Services.AddScoped<IKullaniciRepository, EfKullaniciRepository>();
builder.Services.AddScoped<IBildirimRepository, EfBildirimRepository>();
builder.Services.AddScoped<IAktiviteAnaliziRepository, EfAktiviteAnaliziRepository>();

// İş katmanı
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IParolaHasher, Pbkdf2ParolaHasher>();
builder.Services.AddScoped<IHatirlatmaTakipService, HatirlatmaTakipManager>();
builder.Services.AddScoped<IYasliService, YasliManager>();
builder.Services.AddScoped<IBakiciService, BakiciManager>();
builder.Services.AddScoped<IHatirlatmaService, HatirlatmaManager>();
builder.Services.AddScoped<IAktiviteService, AktiviteManager>();
builder.Services.AddScoped<IOlayService, OlayManager>();
builder.Services.AddScoped<IKimlikService, KimlikManager>();
builder.Services.AddScoped<IBildirimService, BildirimManager>();
builder.Services.AddScoped<IAnomaliService, AnomaliManager>();
builder.Services.AddScoped<IAktiviteAnalizService, AktiviteAnalizManager>();
builder.Services.AddScoped<IYakinPaneliService, YakinPaneliManager>();
builder.Services.AddScoped<IRaporService, RaporManager>();

// Harici API entegrasyonu (Hafta 9). Ayarlar appsettings.json'dan; gizli anahtar yalnızca ortam değişkeni / user-secrets'tan.
// AddHttpClient: HttpClient havuzlanır (her istekte yeni soket açılmaz) ve servis testte sahtesiyle değiştirilebilir.
builder.Services.Configure<NtfyAyarlari>(builder.Configuration.GetSection(NtfyAyarlari.Bolum));
builder.Services.Configure<NominatimAyarlari>(builder.Configuration.GetSection(NominatimAyarlari.Bolum));
builder.Services.AddHttpClient<IBildirimKanali, NtfyBildirimKanali>();
builder.Services.AddHttpClient<IKonumServisi, NominatimKonumServisi>();

// Yapay zekâ bileşeni (Hafta 10): Claude API. Anahtar yalnızca user-secrets / ANTHROPIC_API_KEY; yoksa analiz yalnızca kuralla yapılır.
builder.Services.Configure<YapayZekaAyarlari>(builder.Configuration.GetSection(YapayZekaAyarlari.Bolum));
builder.Services.AddHttpClient<IYapayZekaAnalizcisi, ClaudeAnalizcisi>(h => h.Timeout = Timeout.InfiniteTimeSpan);   // zaman aşımını SDK yönetir

// Arka plan: her dakika kaçırılan hatırlatmalar, 10 saniyede bir bekleyen bildirimler, 10 dakikada bir uzun sessizlik kontrolü, saatte bir aktivite analizi.
builder.Services.AddHostedService<KacirilanHatirlatmaServisi>();
builder.Services.AddHostedService<BildirimGondericiServisi>();
builder.Services.AddHostedService<SessizlikKontrolServisi>();
builder.Services.AddHostedService<AktiviteAnalizServisi>();
builder.Services.AddHostedService<BildirimTemizlikServisi>();

// Sağlık kontrolü (Hafta 14): barındırma ortamı /saglik adresini yoklar; veritabanına bağlanamıyorsa 503 döner.
builder.Services.AddHealthChecks().AddCheck<VeritabaniSaglikKontrolu>("veritabani");

// Oturum çerezini şifreleyen anahtarlar. Varsayılan olarak bellekte/kullanıcı profilinde tutulur: konteyner yeniden
// başlayınca anahtar değişir ve herkesin oturumu düşer. Kalıcı bir klasör (birim/volume) verilirse oraya yazılır.
var anahtarKlasoru = builder.Configuration["VeriKoruma:AnahtarKlasoru"];
if (!string.IsNullOrWhiteSpace(anahtarKlasoru))
    builder.Services.AddDataProtection()
        .SetApplicationName("YasliBakim")
        .PersistKeysToFileSystem(new DirectoryInfo(anahtarKlasoru));

var app = builder.Build();

// Geliştirme ortamında bekleyen migration'ları uygula ve boşsa sentetik örnek veriyi yükle.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<YasliBakimDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IParolaHasher>();
    await context.Database.MigrateAsync();
    await OrnekVeri.YukleAsync(context);
    await OrnekVeri.KullanicilariYukleAsync(context, hasher.Hashle);
}
else if (app.Configuration.GetValue<bool>("Veritabani:OtomatikMigration"))
{
    // Canlıda varsayılan kapalı: şema bilinçli olarak database/01_sema.sql (idempotent) ile güncellenir.
    // Tek örnekli küçük kurulumlarda açılabilir. Örnek veri ve demo hesapları canlıda HİÇBİR ZAMAN yüklenmez.
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<YasliBakimDbContext>().Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// 404, 400 gibi durum kodlarında boş sayfa yerine Türkçe açıklama (durum kodu korunur).
app.UseStatusCodePagesWithReExecute("/Durum/{0}");

app.UseHttpsRedirection();

app.UseRequestLocalization(Kultur.IstekSecenekleri());

app.UseRouting();

// Sıra önemli: önce kim olduğunu bul (authentication), sonra neye yetkisi var bak (authorization).
app.UseAuthentication();
app.UseAuthorization();

// CSS/JS dosyaları giriş sayfasında da gerekli; varsayılan "giriş zorunlu" kuralından muaf.
app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages()
   .WithStaticAssets();
app.MapHealthChecks("/saglik").AllowAnonymous();

app.Run();

// Entegrasyon testlerinde WebApplicationFactory<Program> için.
public partial class Program;
