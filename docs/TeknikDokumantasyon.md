# Teknik Dokümantasyon (Hafta 14)

Bu belge kodu okuyacak ya da geliştirecek biri için sistemin tek sayfalık haritasıdır. Bölümler: mimari, modüller, uç noktalar (sayfa işleyicileri ve harici API'ler), arka plan işleri, hata yönetimi ve yapılandırma. Ayrıntılı tasarım kararları her modülün kendi belgesindedir (tablolarda bağlantılı).

## 1. Mimari özet

Dört katmanlı, tek süreçli bir ASP.NET Core Razor Pages uygulaması:

```mermaid
flowchart LR
    T([Tarayıcı<br/>yaşlı · yakın · yönetici]) -->|HTTPS, çerez oturumu| S
    subgraph S["yaslibakimapp (Sunum)"]
        SP[Razor Pages<br/>+ PageModel]
        SA[Arka plan servisleri<br/>PeriodicTimer]
        SE[Entegrasyon<br/>ntfy · Nominatim · Claude]
    end
    subgraph B["YasliBakim.Business (İş)"]
        BM[Manager'lar<br/>servis arayüzleri]
        BK[Kurallar<br/>saf, test edilebilir]
    end
    subgraph D["YasliBakim.DataAccess (Veri)"]
        DR[Repository'ler]
        DC[(EF Core<br/>DbContext)]
    end
    SP --> BM
    SA --> BM
    BM --> BK
    BM --> DR --> DC --> SQL[(SQL Server)]
    BM -.arayüz.-> SE
    SE --> X1[ntfy.sh]
    SE --> X2[Nominatim]
    SE --> X3[Claude API]
```

Temel ilkeler:
- **Bağımlılık yalnızca aşağıya.** İş katmanı ASP.NET'i, sunum katmanı EF Core sorgularını bilmez.
- **Kurallar saf statik sınıflarda.** `Kurallar/*Kurallari.cs` girdi alıp sonuç döndürür; veritabanı ve saat bilmez. Testlerin çoğu bunlara yazılır.
- **Saat dışarıdan verilir.** `TimeProvider` DI'dan gelir; testler `SabitSaat` ile zamanı ileri alır (ör. "5 dakika sonra yükseltme").
- **Harici servisler arayüz arkasında.** `IBildirimKanali`, `IKonumServisi`, `IYapayZekaAnalizcisi` iş katmanında tanımlıdır; HTTP gerçeklemeleri sunum katmanındadır. Testlerde sahteleriyle değiştirilir.

Proje yapısı, bağımlılık tablosu ve gerekçeler: [Mimari.md](Mimari.md). Veri modeli: [ER-Diyagrami.md](ER-Diyagrami.md), [Veritabani.md](Veritabani.md).

## 2. Modüller

| Modül | Sayfa(lar) | Servis (Business) | Kurallar | Belge |
|---|---|---|---|---|
| Kimlik ve roller | `Hesap/Giris`, `Kayit`, `Cikis`, `Yonetim/Kullanicilar` | `KimlikManager` | `Pbkdf2ParolaHasher`, hesap kilidi | [Guvenlik.md](Guvenlik.md) |
| Yaşlı profili, bakıcı ataması | `Yaslilar/Detay` | `YasliManager`, `BakiciManager` | — | [Veritabani.md](Veritabani.md) |
| Hatırlatma | `Hatirlatmalar/Duzenle`, `Panelim` (onay) | `HatirlatmaManager`, `HatirlatmaTakipManager` | `Zamanlama/HatirlatmaZamanlayici`, `HatirlatmaKurallari` | [Hatirlatma.md](Hatirlatma.md) |
| Günlük durum, aktivite | `Panelim`, `Aktiviteler/Yeni`, `Aktiviteler/Gecmis` | `AktiviteManager` | `AktiviteKurallari` | [GunlukDurum.md](GunlukDurum.md) |
| Olaylar ve anomali | `Index` (Genel bakış) | `OlayManager`, `AnomaliManager` | `AnomaliKurallari` | [Anomali.md](Anomali.md) |
| Acil buton, konum, anlık bildirim | `Panelim` (acil), `Hesap/Bildirim` | `BildirimManager` | `BildirimKurallari` | [Entegrasyon.md](Entegrasyon.md) |
| Yapay zekâ aktivite analizi | `Analiz/Index` | `AktiviteAnalizManager` | `AktiviteAnalizKurallari` | [YapayZekaBileseni.md](YapayZekaBileseni.md) |
| Yakın paneli | `Index`, açık olay rozeti (ViewComponent) | `YakinPaneliManager` | `YakinPaneliKurallari` | [YakinPaneli.md](YakinPaneli.md) |
| Bakım raporu, bildirim geçmişi | `Rapor/Index`, `Bildirimler/Index` | `RaporManager` | `BakimRaporuKurallari`, `Raporlama/CsvYazici` | [BakimRaporu.md](BakimRaporu.md) |
| Dağıtım altyapısı | `Durum`, `Error`, `Privacy`, `/saglik` | — | `Kultur`, `VeritabaniSaglikKontrolu` | [Kurulum.md](Kurulum.md) |

## 3. Uç noktalar

Uygulamanın JSON API'si yoktur. İstemci tarayıcıdır; her sayfa bir GET ve adlandırılmış POST işleyicileri (handler) sunar. POST'ların hepsi antiforgery belirteci ister (Razor Pages varsayılanı). Varsayılan kural "giriş zorunlu"dur; herkese açık sayfalar `[AllowAnonymous]` ile işaretlidir.

Yetki iki katmanlıdır:
1. **Rol:** sayfa sınıfındaki `[Authorize(Roles = …)]`.
2. **Sahiplik:** bakıcı yalnızca atandığı yaşlıyı görür. Bu kontrol hem sayfada hem serviste yapılır. Yetkisiz istek `/Hesap/ErisimEngellendi`'ye yönlendirilir; olmayan kayıt 404 döner.

| Adres | GET | POST işleyicileri (`?handler=`) | Rol | Önemli parametreler |
|---|---|---|---|---|
| `/` | Olay listesi, durum kartları | `Goruldu`, `Cozuldu`, `TopluCoz` | Yönetici, Bakıcı | `FiltreYasli`, `FiltreTur`, `FiltreSeviye` |
| `/Panelim` | Yaşlının bugünkü hatırlatmaları | `Yanit` (alındı/atlandı), `Durum` (ruh hali, ağrı, not), `Acil` (enlem, boylam, doğruluk) | Yaşlı | — |
| `/Aktiviteler/Yeni` | Aktivite formu | (varsayılan) kaydet | Yaşlı, Bakıcı | `YasliId` |
| `/Aktiviteler/Gecmis` | Günlük özet + kayıtlar | `Sil` | Giriş yapmış + sahiplik | `yasliId`, `Baslangic`, `Bitis` (en fazla 30 gün), `Tur` |
| `/Hatirlatmalar/Duzenle/{id?}` | Yeni / düzenle formu | (varsayılan) kaydet | Yönetici, Bakıcı | `YasliId` |
| `/Yaslilar/Detay/{id}` | Profil, hatırlatmalar, 7 günlük özet | `PasifeAl`, `AktifEt` | Yönetici, Bakıcı | `hatirlatmaId` |
| `/Analiz` | Son analizler | `Analiz` (şimdi analiz et) | Yönetici, Bakıcı | `yasliId` |
| `/Rapor` | Bakım raporu ve grafikler | — | Yönetici, Bakıcı | `YasliId`, `Gun` ∈ {7, 30, 90} |
| `/Rapor?handler=Csv` | **CSV indirme** | — | Yönetici, Bakıcı | aynı |
| `/Bildirimler` | Bildirim geçmişi (50'şer sayfa) | — | Yönetici, Bakıcı | `YasliId`, `Durum`, `Baslangic`, `Bitis`, `Sayfa` |
| `/Bildirimler?handler=Csv` | **CSV indirme** (en fazla 5000 satır) | — | Yönetici, Bakıcı | aynı |
| `/Hesap/Bildirim` | ntfy konusu ve tercih | `Kaydet`, `Tercih`, `Test` | Bakıcı | `Konu`, `EnAzSeviye` |
| `/Yonetim/Kullanicilar` | Kullanıcı listesi | `KilidiKaldir` | Yönetici | `id` |
| `/Hesap/Giris`, `/Hesap/Kayit` | Form | (varsayılan) | Herkese açık | — |
| `/Hesap/Cikis` | → ana sayfa | (varsayılan) çıkış | Giriş yapmış | — |
| `/Privacy` | Gizlilik ve veri | — | Herkese açık | — |
| `/Durum/{kod}` | Türkçe 404/400 sayfası | — | Herkese açık | — |
| `/saglik` | `Healthy` / `Unhealthy` (düz metin) | — | Herkese açık | — |

CSV dosyaları şöyle üretilir:
- Ayırıcı `;`, kodlama UTF-8 BOM, sayılar tr-TR biçiminde; Excel'de doğrudan açılır.
- `=`, `+`, `-`, `@` ile başlayan hücrelerin başına `'` eklenir (formül enjeksiyonu koruması).

### Kullanılan harici API'ler

| Servis | Ne için | Çağrı | Hata olursa | Gerçekleme |
|---|---|---|---|---|
| **ntfy** | Yakına anlık bildirim | `POST {SunucuAdresi}/{konu}`; başlık, öncelik, etiket; isteğe bağlı `Authorization: Bearer` | Bildirim `Bekliyor` kalır, katlanarak artan beklemeyle (30 sn, 60 sn …) yeniden denenir (en fazla 3 deneme); kalıcı hatada `Basarisiz` | `Entegrasyon/NtfyBildirimKanali.cs` |
| **Nominatim** (OpenStreetMap) | Acil butonda koordinattan adres | `GET /reverse?format=jsonv2&lat=&lon=&zoom=18&accept-language=tr`; `User-Agent` zorunlu; bildirim gönderilirken çağrılır | Adres boş kalır, koordinat ve harita bağlantısı yine gönderilir | `Entegrasyon/NominatimKonumServisi.cs` |
| **Claude API** | Haftalık aktivite örüntüsü analizi | Resmî C# SDK (`Anthropic`), `claude-opus-5-5`, JSON şemasıyla yapılandırılmış çıktı (`OutputConfig`) | Kural tabanlı sonuç kullanılır; kaynak "Kural (yapay zekâ yanıtı kullanılamadı)" olarak gösterilir | `Entegrasyon/ClaudeAnalizcisi.cs` |

Ayrıntı ve sözleşmeler: [Entegrasyon.md](Entegrasyon.md), [YapayZekaBileseni.md](YapayZekaBileseni.md).

## 4. Arka plan işleri

Hepsi `BackgroundService` + `PeriodicTimer`. İlk tur uygulama açılınca hemen çalışır. Her tur kendi DI kapsamını (scope) açar. Bir turdaki hata günlüğe yazılır ve servis durmaz; bu davranış Hafta 13'te beş servis için test edildi.

| Servis | Sıklık | Ne yapar |
|---|---|---|
| `KacirilanHatirlatmaServisi` | 1 dk | Onay süresi geçen dozları "kaçırıldı" yapar, olay açar (art arda kaçırmada seviye yükselir) |
| `BildirimGondericiServisi` | 10 sn | Bekleyen bildirimleri gönderir; acil olay 5 dk görülmezse tüm yakınlara tekrar bildirim planlar |
| `SessizlikKontrolServisi` | 10 dk | Uzun süre haber alınamayan yaşlı için olay açar |
| `AktiviteAnalizServisi` | 1 sa | Analizi bayatlamış yaşlılar için kural + yapay zekâ analizi |
| `BildirimTemizlikServisi` | 24 sa | 180 günden eski, gönderilmiş/atlanmış bildirim kayıtlarını siler |

## 5. Uçtan uca örnek akış: acil buton

```mermaid
sequenceDiagram
    actor Y as Yaşlı
    participant P as Panelim
    participant O as OlayManager
    participant DB as Veritabanı
    participant G as BildirimGondericiServisi<br/>(BildirimManager)
    participant K as Nominatim
    participant N as ntfy
    actor B as Yakın
    Y->>P: Acil butona basar (konum izni varsa koordinat)
    P->>O: AcilButonAsync(yaşlı oturumdan, konum)
    O->>DB: Olay (Kritik) + her yakın için Bildirim(Bekliyor)
    P-->>Y: "Yakınlarınıza haber verildi"
    G->>DB: ≤10 sn içinde bekleyenleri al
    G->>K: Koordinattan adres (5 sn zaman aşımı)
    K-->>G: Adres ya da hata (koordinatla devam)
    G->>N: POST /konu (ACİL: ad, saat, konum, telefon)
    N-->>B: Telefona anlık bildirim
    B->>P: Genel bakış → "Gördüm" (ilk tepki zamanı yazılır)
    Note over G,B: 5 dk içinde kimse "Gördüm" demezse<br/>tüm yakınlara "TEKRAR – ACİL"
```

Bu akış `UctanUcaTestleri`'nde sahte saat ve sahte bildirim kanalıyla adım adım doğrulanır.

## 6. Hata yönetimi

| Hata türü | Örnek | Nerede yakalanır | Kullanıcı ne görür |
|---|---|---|---|
| **İş kuralı ihlali**: `IsKuraliHatasi` | "Süre 1 ile 480 dakika arasında olmalı", "Bu olay zaten çözüldü" | Sayfa (`catch (IsKuraliHatasi)`) | Mesajın kendisi, aynı sayfada |
| Yetkisiz erişim | Başka yaşlının raporu | Sayfa / servis | Erişim engellendi sayfası |
| Olmayan kayıt | `/Yaslilar/Detay/999999` | Sayfa (`NotFound()`) | Türkçe "Sayfa bulunamadı" (404) |
| Model bağlama hatası | `Gun=abc` | ModelState | Varsayılan değer ya da form hatası |
| **Beklenmeyen hata**: programlama hatası, veritabanı kopması | Taşma, `NullReferenceException` | Ara katman (`UseExceptionHandler`) | "Bir hata oluştu" + hata kodu; ayrıntı yalnızca günlükte |
| Harici servis hatası | ntfy 500, Claude zaman aşımı | Entegrasyon sınıfı | Hiçbir şey; yeniden deneme ya da kurala yedekleme |

**Neden tek bir iş kuralı hata tipi?** Hafta 13'e kadar iş katmanı düz `ArgumentException` / `InvalidOperationException` fırlatıyordu, sayfalar da bunları yakalıyordu. .NET'in kendi hataları da bu tiplerden türediği için programlama hataları da yakalanıyordu. Örneğin tarih taşması (`ArgumentOutOfRangeException`) kullanıcıya "Value to add was out of range" diye gösteriliyor ve günlüğe hiç düşmüyordu. Artık yalnızca iş katmanının bilerek fırlattığı `IsKuraliHatasi` yakalanıyor. Bu daraltma yapılınca iki gizli hata hemen ortaya çıktı ([HataListesi.md](HataListesi.md) #19, #20).

## 7. Yapılandırma

Tüm anahtarlar, varsayılanlar ve hangilerinin gizli olduğu: [Kurulum.md § 2](Kurulum.md#2-yapılandırma-ve-ortam-değişkenleri).

## 8. Test

353 test: birim, bileşen, sayfa ve uçtan uca. Bellekte SQLite ve sahte saat kullanılır; ağ gerekmez. Piramit, kapsam ve mutasyon kontrolleri: [TestRaporu.md](TestRaporu.md).

## 9. Geliştirici notları

- **Yeni migration:** `dotnet ef migrations add Ad --project YasliBakim.DataAccess --startup-project yaslibakimapp`. Ardından `database/01_sema.sql` yeniden üretilir: `dotnet ef migrations script --idempotent --project YasliBakim.DataAccess --startup-project yaslibakimapp -o database/01_sema.sql`.
- **Sürüm:** `Directory.Build.props` → `Version`. Alt bilgide görünür. Her hafta [CHANGELOG.md](../CHANGELOG.md) güncellenir ve `git tag -a vX.Y.Z` ile etiketlenir.
- **Adlandırma:** Türkçe (alan dili Türkçe; sınavda ve kullanıcıyla aynı terimler). Çerçeveden gelen adlar (`OnGetAsync`, `Program`) olduğu gibi kalır.
