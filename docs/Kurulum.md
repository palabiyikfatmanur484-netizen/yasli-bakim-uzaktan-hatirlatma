# Kurulum, Yapılandırma ve Dağıtım (Hafta 14)

Bu belge projeyi **ilk kez gören birinin** kendi bilgisayarında çalıştırabilmesi ve bir sunucuya taşıyabilmesi için yazıldı.

| Dosya | Ne işe yarar |
|---|---|
| [`yaslibakimapp/appsettings.json`](../yaslibakimapp/appsettings.json) | Gizli olmayan varsayılanlar (yerel LocalDB, ntfy/Nominatim adresleri, model adı) |
| [`yaslibakimapp/appsettings.Production.json`](../yaslibakimapp/appsettings.Production.json) | Canlı ortam: bağlantı dizesi **bilerek boş**, günlük düzeyi `Warning` |
| [`Dockerfile`](../Dockerfile), [`.dockerignore`](../.dockerignore) | Konteyner imajı (çok aşamalı, root olmayan kullanıcı) |
| [`docker-compose.yml`](../docker-compose.yml), [`.env.example`](../.env.example) | Uygulama + SQL Server; gizli değerler `.env` dosyasından |
| [`yaslibakimapp/Kultur.cs`](../yaslibakimapp/Kultur.cs) | Sunucunun dilinden bağımsız Türkçe biçimlendirme |
| [`yaslibakimapp/Servisler/VeritabaniSaglikKontrolu.cs`](../yaslibakimapp/Servisler/VeritabaniSaglikKontrolu.cs) | `/saglik` uç noktası |
| [`YasliBakim.Tests/DagitimTestleri.cs`](../YasliBakim.Tests/DagitimTestleri.cs) | Sağlık kontrolü, durum sayfaları, dil, eksik ayarda durma testleri |

## 1. Yerel kurulum (Windows, 5 dakika)

**Gereksinimler**
- [.NET 10 SDK](https://dotnet.microsoft.com/download): `dotnet --version` 10.x göstermeli.
- SQL Server **LocalDB**: Visual Studio ile gelir. Yoksa [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) kurulumunda "LocalDB" seçilir. Kontrol: `sqllocaldb info` çıktısında `MSSQLLocalDB` olmalı.
- Git.

**Adımlar**

```bash
git clone https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma.git
cd yasli-bakim-uzaktan-hatirlatma
dotnet build YasliBakim.slnx
dotnet run --project yaslibakimapp
```

Tarayıcıda konsolda yazan adres açılır (ör. `http://localhost:5197`). İlk açılışta uygulama Development ortamında:
1. Veritabanını (`YasliBakimDb`) migration'larla **kendisi oluşturur**.
2. Sentetik örnek veriyi ve demo hesaplarını yükler. Parolası hepsinde `Demo1234` olan hesaplar:

| Hesap | Rol | Ne görür |
|---|---|---|
| `yonetici@ornek.test` | Yönetici | Tüm yaşlılar, kullanıcı yönetimi |
| `selin@ornek.test` | Bakıcı / yakın | Atandığı yaşlılar (Ayşe, Fatma, Zeynep), olaylar, rapor |
| `ayse@ornek.test` | Yaşlı | Kendi paneli: hatırlatma onayı, günlük durum, acil buton |

Tam liste: [Guvenlik.md](Guvenlik.md#demo-hesapları-yalnızca-geliştirme-ortamı).

**Testler** (veritabanı gerekmez; bellekte SQLite):

```bash
dotnet test YasliBakim.slnx
```

### Sık karşılaşılan sorunlar

| Belirti | Neden | Çözüm |
|---|---|---|
| `A network-related or instance-specific error ... (localdb)` | LocalDB kurulu değil ya da durmuş | `sqllocaldb start MSSQLLocalDB`; yoksa SQL Server Express + LocalDB kur |
| `Veritabanı bağlantı dizesi ayarlı değil` | `ASPNETCORE_ENVIRONMENT=Production` ama bağlantı dizesi verilmemiş | Aşağıdaki ortam değişkenini tanımla ya da Development'ta çalıştır |
| Giriş yapınca tekrar giriş sayfası açılıyor (canlıda) | Oturum çerezi canlıda yalnızca HTTPS ile gönderilir | Siteyi HTTPS ile aç; ters vekil (proxy) arkasındaysa `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` |
| Her yeniden başlatmada herkesin oturumu düşüyor | Çerez şifreleme anahtarları kalıcı değil | `VeriKoruma__AnahtarKlasoru` ile kalıcı bir klasör ver |
| Hatırlatmalar 3 saat geç geliyor | Sunucu/konteyner UTC saatinde | `TZ=Europe/Istanbul` (Linux) ya da `WEBSITE_TIME_ZONE=Turkey Standard Time` (Azure Windows) |
| `Failed to determine the https port for redirect` uyarısı | Yalnızca HTTP adresiyle çalıştırılmış | Yerelde zararsız; canlıda TLS ters vekilde sonlanır |

## 2. Yapılandırma ve ortam değişkenleri

ASP.NET Core ayarları şu sırayla okur; **sonra gelen öncekini ezer**:
`appsettings.json` → `appsettings.{Ortam}.json` → user-secrets (yalnızca Development) → **ortam değişkenleri** → komut satırı.

Ortam değişkeninde iç içe anahtarlar `:` yerine **çift alt çizgi** `__` ile yazılır: `Bildirim:Ntfy:Token` → `Bildirim__Ntfy__Token`.

| Ortam değişkeni | Zorunlu mu | Gizli mi | Varsayılan / açıklama |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Evet (canlıda) | Hayır | `Production`. `Development` canlıda **asla** kullanılmaz: örnek veri ve demo hesapları yüklenir, ayrıntılı hata sayfası açılır |
| `ConnectionStrings__DefaultConnection` | **Canlıda evet** | **Evet** (SQL parolası içerebilir) | Yerelde LocalDB. Canlıda boşsa uygulama açılmaz ve nedenini yazar |
| `Veritabani__OtomatikMigration` | Hayır | Hayır | `false`. `true` ise açılışta migration uygulanır (tek örnekli kurulum için) |
| `VeriKoruma__AnahtarKlasoru` | Önerilir | Klasör gizli tutulmalı | Oturum çerezi anahtarlarının yazılacağı kalıcı klasör. Verilmezse yeniden başlatmada oturumlar düşer |
| `TZ` | Linux'ta evet | Hayır | `Europe/Istanbul`. Hatırlatma saatleri sunucunun yerel saatine göre çalışır |
| `ASPNETCORE_HTTP_PORTS` / `ASPNETCORE_URLS` | Hayır | Hayır | Dinlenecek port/adres (konteynerde `8080`) |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | Ters vekil arkasında evet | Hayır | `true`: gerçek istemci IP'si ve HTTPS bilgisi vekilin başlıklarından alınır |
| `Bildirim__Ntfy__Token` | Hayır | **Evet** | ntfy erişim anahtarı. Yoksa herkese açık konular kullanılır |
| `Bildirim__Ntfy__SunucuAdresi` | Hayır | Hayır | `https://ntfy.sh` (kendi ntfy sunucunuz olabilir) |
| `ANTHROPIC_API_KEY` ya da `YapayZeka__ApiKey` | Hayır | **Evet** | Yapay zekâ analizi için. Yoksa analiz yalnızca kural tabanlı yapılır |
| `YapayZeka__Etkin` | Hayır | Hayır | `true`. `false` ise modele hiç istek gitmez |
| `YapayZeka__Model` | Hayır | Hayır | `claude-opus-5-5` |
| `Konum__Nominatim__Etkin` | Hayır | Hayır | `true`. `false` ise acil butonda yalnızca koordinat gösterilir |
| `Konum__Nominatim__KullaniciAjani` | Hayır | Hayır | Nominatim kullanım kuralı gereği uygulamayı tanıtan ad |

**Gizli değerler nerede durur?**
- Geliştirmede: `dotnet user-secrets set "Bildirim:Ntfy:Token" "..." --project yaslibakimapp`. Değer, depo dışında, kullanıcı profilinde (`%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json`) saklanır.
- Canlıda: barındırma ortamının gizli değer yönetimi (Azure App Service "Application settings" / Key Vault, Docker secrets, GitHub Actions secrets) ya da sunucudaki ortam değişkeni.
- Depoda: **hiçbir zaman.** `.env` `.gitignore`'dadır. Depoda yalnızca değeri boş `.env.example` vardır.

Her sürümden önce depoda gizli değer taraması yapılır (Hafta 14'te tüm geçmiş tarandı, bulgu yok):

```bash
git log -p --all | grep -nE "sk-ant-|tk_[A-Za-z0-9]{20}|Password=[^;$ ]{4}|ApiKey\"\s*:\s*\"[^\"]+" 
```

## 3. Canlıya alma

### 3.1 Yayın çıktısı (her yöntemde aynı)

```bash
dotnet publish yaslibakimapp/yaslibakimapp.csproj -c Release -o ./yayin
```

Çıktıda `appsettings.Development.json` **yoktur** (proje dosyasında yayından çıkarıldı). Kullanıcı gizli değerleri de yoktur.

Çalıştırma örneği (Windows, PowerShell):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__DefaultConnection = "Server=...;Database=YasliBakimDb;User Id=...;Password=...;TrustServerCertificate=True"
$env:VeriKoruma__AnahtarKlasoru = "D:\yaslibakim\anahtarlar"
dotnet .\yayin\yaslibakimapp.dll
```

### 3.2 Veritabanı şeması

İki yol var:

| Yol | Ne zaman | Nasıl |
|---|---|---|
| **SQL betiği (önerilen)** | Canlı ortam, birden çok örnek, DBA onayı | [`database/01_sema.sql`](../database/01_sema.sql) idempotent'tir (her migration'ı "uygulanmış mı?" diye kontrol eder). Yeni sürümde aynı betik tekrar çalıştırılır: `sqlcmd -S <sunucu> -d YasliBakimDb -i database/01_sema.sql` |
| Açılışta migration | Tek örnekli küçük kurulum, deneme ortamı | `Veritabani__OtomatikMigration=true` |

Örnek veri ve demo hesapları **yalnızca Development'ta** yüklenir. Canlıda ilk yönetici hesabı SQL ile ya da kayıt sayfasından açılıp rolü SQL ile yükseltilerek oluşturulur.

### 3.3 Docker

```bash
cp .env.example .env        # SQL_PAROLA ve isteğe bağlı anahtarları doldur
docker compose up --build   # uygulama: http://localhost:8080 , sağlık: /saglik
```

İmaj şöyle kurulu:
- İki aşamalı: SDK ile derlenir, yalnızca ASP.NET çalışma zamanı imajına kopyalanır.
- Root olmayan kullanıcıyla (`$APP_UID`) çalışır.
- `TZ=Europe/Istanbul` ayarlıdır.
- Anahtar klasörü bir birime (volume) bağlanır.

> **Dürüst not:** Geliştirme makinesinde Docker kurulu olmadığı için `Dockerfile` ve `docker-compose.yml` **derlenip denenmedi**. İmajın içinde çalışacak olan yayın çıktısı ise aynı ayarlarla (Production, yalnızca ortam değişkenleri, kalıcı anahtar klasörü) denendi. Sonuçlar aşağıda.

### 3.4 Sağlık kontrolü

`GET /saglik`:
- Giriş istemez.
- Veritabanına bağlanabiliyorsa `200 Healthy`, bağlanamıyorsa `503 Unhealthy` döner.
- Yanıtta bağlantı dizesi, sürüm ya da hata ayrıntısı yoktur; hata yalnızca günlüğe yazılır.

Yük dengeleyici, Azure App Service "Health check" ya da Kubernetes `livenessProbe` bu adresi kullanır.

### 3.5 Canlıya almadan önce kontrol listesi

- [ ] `ASPNETCORE_ENVIRONMENT=Production` (örnek veri ve demo hesapları yüklenmez)
- [ ] Bağlantı dizesi ortam değişkeninden; SQL kullanıcısı yalnızca bu veritabanında yetkili (sa değil)
- [ ] Şema `database/01_sema.sql` ile güncel
- [ ] HTTPS: TLS sertifikası ters vekilde ya da Kestrel'de; HSTS açık (Production'da otomatik)
- [ ] `VeriKoruma__AnahtarKlasoru` kalıcı ve yedekli bir klasör; erişimi yalnızca uygulama kullanıcısına açık
- [ ] `TZ` / saat dilimi Türkiye
- [ ] `/saglik` izleniyor
- [ ] ntfy konusu tahmin edilemez ya da `Bildirim__Ntfy__Token` tanımlı (bildirimde yaşlının adı ve açıklama gider, bkz. [Gizlilik sayfası](../yaslibakimapp/Pages/Privacy.cshtml))
- [ ] Gizli değer taraması temiz

## 4. Doğrulama (Hafta 14, bu makinede yapılan)

Yayın çıktısı (`dotnet publish -c Release`) `ASPNETCORE_ENVIRONMENT=Production` ile, ayarlar **yalnızca ortam değişkenlerinden** verilerek LocalDB'ye karşı çalıştırıldı:

| Deneme | Beklenen | Sonuç |
|---|---|---|
| Bağlantı dizesi olmadan başlat | Açılmaz, nedeni yazar | ✅ `Veritabanı bağlantı dizesi ayarlı değil. ConnectionStrings__DefaultConnection ...` |
| `GET /saglik` | 200, yalnızca `Healthy` | ✅ |
| Olmayan adres (girişsiz) | Giriş sayfasına yönlendirme | ✅ 302 |
| HTTPS üzerinden demo bakıcı girişi | 302 → ana sayfa 200 | ✅ |
| `Accept-Language: en-US` ile aktivite geçmişi | Gün adları Türkçe (`14.12 Pzt` … `20.12 Paz`) | ✅ |
| Uygulamayı durdur–başlat, aynı çerezle ana sayfa | Oturum düşmez (200) | ✅ anahtar klasörde kalıcı |
| Yayın klasöründe `appsettings.Development.json` | Yok | ✅ |
| Günlükte hata | Yok | ✅ yalnızca "geliştirme sertifikası güvenilir değil" uyarısı (yerel sertifika) |

## Sözlü sınav soruları (Hafta 14)

**README'de hangi bölümler olmalı, neden?**
Projeyi ilk gören kişinin sırayla sorduğu sorular:
1. **Ne bu?** Bir paragraf amaç ve durum (sürüm, test sayısı).
2. **Ne yapıyor?** Modül tablosu.
3. **Hangi teknolojiyle?**
4. **Nasıl çalıştırırım?** Gereksinim, klon, `dotnet run`, demo hesapları.
5. **Nasıl test ederim?**
6. **Neyi yapılandırırım?** Ortam değişkenleri, gizli anahtarlar.
7. **Daha fazlası nerede?** Mimari, teknik doküman, dağıtım bağlantıları.
8. **Ne durumda?** Yol haritası, değişiklik günlüğü.

README kısa tutulup ayrıntı `docs/` altına bağlanır. Böylece README güncel kalır, ayrıntı da kaybolmaz.

**Neden ortam değişkenleri?**
- **Güvenlik:** Gizli değer (SQL parolası, API anahtarı) depoya girmez. Depo herkese açık olsa da sızmaz; anahtar değişince kod değişmez.
- **Taşınabilirlik:** Aynı derleme çıktısı (aynı imaj) geliştirme, test ve canlıda yalnızca ortam değişkeni değiştirilerek çalışır ("bir kez derle, her yerde çalıştır"; 12-Factor uygulaması, III. madde).
- **Standart:** Docker, Azure, GitHub Actions'ın hepsi ortam değişkeni verir. ASP.NET Core bunları ek kod olmadan okur ve `appsettings.json`'ı ezer.

Canlıda bağlantı dizesinin bilerek boş bırakılması da bunun parçası. Unutulursa uygulama yanlış veritabanına (yerel LocalDB) sessizce bağlanmaya çalışmaz; açılışta nedenini söyleyerek durur.

**Başka biri projeyi nasıl çalıştırır?**
1. .NET 10 SDK ve LocalDB kurar.
2. `git clone` → `dotnet run --project yaslibakimapp` çalıştırır.
3. Veritabanı ve demo verisi kendiliğinden oluşur.
4. `selin@ornek.test` / `Demo1234` ile girer.

Hiçbir anahtar gerekmez: ntfy anahtarsız, yapay zekâ anahtarsız (kural tabanlı) çalışır. Bunun kanıtı olarak testler veritabanı ve ağ olmadan çalışır (`dotnet test`, 353 test). Docker'ı olan biri `docker compose up` ile SQL Server dahil ayağa kaldırır.

**Hangi kullanılabilirlik iyileştirmesini yaptın?**
Ayrıntı: [Erisilebilirlik.md](Erisilebilirlik.md).
- En etkilisi mobil yazı boyutu: şablondan kalan 14px idi; yaşlı kullanıcı panelini telefondan kullandığı için 16px'e çıkarıldı.
- Belirgin klavye odağı ve "İçeriğe geç" bağlantısı eklendi.
- Menüde bulunulan sayfa işaretlendi; uyarılara ekran okuyucu rolü verildi.
- İngilizce kalan şablon sayfaları (hata, gizlilik, menü düğmesi) Türkçeleştirildi.
- 404/400 için Türkçe açıklayıcı sayfa eklendi.
- Teknik hata mesajlarının kullanıcıya gösterilmesi engellendi (`IsKuraliHatasi`).

**Dağıtımda hangi sorunla karşılaştın / karşılaşılabilir?**
Dördü gerçekten bulundu, biri tasarımla önlendi:
1. **Dil:** Geliştirme makinesi tr-TR olduğu için tarihler Türkçe görünüyordu. Linux konteynerinde "Pzt" yerine "Mon" çıkacaktı. Kültür sabitlendi; test, sunucu dili en-US yapılarak yazıldı ve düzeltme kaldırılınca kırıldığı görüldü.
2. **Saat dilimi:** Konteyner UTC çalışır; 08:00 ilacı 11:00'de hatırlatılırdı. `TZ=Europe/Istanbul` ayarlandı.
3. **Oturum anahtarları:** Konteyner yeniden başlayınca herkes çıkış yapmış olurdu. Kalıcı anahtar klasörü eklendi ve durdur–başlat ile denendi.
4. **HTTPS/vekil:** Canlıda çerez yalnızca HTTPS ile gönderilir. TLS'yi ters vekil sonlandırıyorsa `ASPNETCORE_FORWARDEDHEADERS_ENABLED` gerekir; yoksa giriş döngüye girer.
5. **Eksik ayar:** Bağlantı dizesi unutulursa ilk istekte anlaşılmaz 500 yerine açılışta açık mesaj verilir (tasarımla önlendi).

## Teorik kavramlar

- **12-Factor App:** yapılandırma ortamda (III), bağımlılıklar açıkça bildirilir (II), derleme / yayın / çalıştırma ayrı (V), süreçler durumsuz (VI). Oturum çerezde, anahtarlar paylaşılan klasörde olduğu için birden çok örnek çalıştırılabilir.
- **Yapılandırma katmanları:** sonraki kaynak öncekini ezer. Gizli olmayan varsayılan dosyada, gizli ve ortama özgü değer ortam değişkeninde durur.
- **Sağlık kontrolü (health check):** barındırma ortamının örneği yeniden başlatma ya da trafikten çıkarma kararı için kullandığı uç nokta. Ayrıntı sızdırmamalıdır.
- **Data Protection:** ASP.NET Core'un çerez ve antiforgery belirteçlerini şifreleyen anahtar halkası. Kalıcı değilse yeniden başlatmada geçersizleşir. Birden çok örnekte paylaşılmalıdır.
- **Çok aşamalı Docker imajı:** derleme araçları son imaja girmez; imaj küçülür, saldırı yüzeyi azalır.

## Bilinen sınırlar

- Docker dosyaları denenmedi (bkz. 3.3).
- Anahtar klasöründeki anahtarlar diskte şifresiz durur (`No XML encryptor configured` uyarısı). Klasörün erişimi kısıtlanmalı. Windows'ta `ProtectKeysWithDpapi`, bulutta Key Vault ile şifrelenebilir.
- Hız sınırlama (rate limiting) yok. Giriş denemesi hesap kilidiyle (5 deneme) sınırlı ama IP tabanlı sınır yok ([IlerlemeRaporu.md](IlerlemeRaporu.md)).
- Arka plan servisleri her örnekte çalışır. Birden çok örnekte aynı bildirim iki kez gönderilebilir; tek örnek ya da dağıtık kilit gerekir.

Yapay zekâ kullanımı: [YapayZekaGunlugu.md](YapayZekaGunlugu.md#hafta-14-ayrıntısı).
