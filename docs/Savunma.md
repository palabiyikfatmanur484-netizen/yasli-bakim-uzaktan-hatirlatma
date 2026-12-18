# Final Entegrasyon ve Savunma (Hafta 15, `v1.0.0`)

Bu belge final sunumu ve demo için hazırlandı: sistemin son hâli, uçtan uca doğrulaması, demo betiği, sunum akışı ve sözlü sınav soruları.

| Dosya | Ne işe yarar |
|---|---|
| [`YasliBakim.Tests/FinalEntegrasyonTestleri.cs`](../YasliBakim.Tests/FinalEntegrasyonTestleri.cs) | Yetki matrisi (3 rol × 17 adres + girişsiz) ve Hafta 7–14'ü zincirleyen final senaryosu |
| [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) | Her push'ta derleme, 388 test ve yayın çıktısı (GitHub Actions) |
| [`docs/Kurulum.md`](Kurulum.md), [`docs/TeknikDokumantasyon.md`](TeknikDokumantasyon.md) | Çalıştırma, dağıtım, mimari ve uç noktalar |

## 1. Sayılarla son durum

| | |
|---|---|
| Sürüm | `v1.0.0`. Etiketler `v0.1.0` (vize) → `v0.2.0` … `v0.6.0` → `v1.0.0` |
| Katmanlar | 4 proje: Entities, DataAccess, Business, Razor Pages uygulaması |
| Veri modeli | 9 varlık, 8 migration, CHECK kısıtları ve bileşik indeksler |
| İş servisi / arka plan işi | 12 servis, 5 zamanlanmış arka plan işi |
| Harici servis | 3: ntfy (bildirim), Nominatim (adres), Claude API (aktivite analizi, isteğe bağlı) |
| Kod | ~8.700 satır uygulama (C# + Razor, migration hariç), ~4.900 satır test |
| Test | **388** (birim, bileşen, sayfa, uçtan uca); satır kapsamı %98, dal %90 (Hafta 13 ölçümü) |
| Belgelenen ve düzeltilen hata | 21 ([HataListesi.md](HataListesi.md)) |

## 2. Final entegrasyon doğrulaması

### 2.1 Yetki matrisi

Her rolün her sayfada ne gördüğü hem testte (bellekte SQLite) hem de gerçek uygulamada (LocalDB, Development) denendi. Sonuçlar **19 satırın 19'unda aynı**. Gerçek uygulamada iki CSV indirmesi de denendi; günlükte hata yok.

A = açılır, E = erişim engellendi. F = Selin'e atanmış yaşlı (Fatma), M = atanmamış yaşlı (Mehmet).

| Adres | Yönetici | Bakıcı (Selin) | Yaşlı (Ayşe) |
|---|---|---|---|
| `/` Genel bakış | A | A | E |
| `/Panelim` | E | E | A |
| `/Aktiviteler/Yeni?yasliId=F` | E | A | A |
| `/Aktiviteler/Gecmis?yasliId=F` | A | A | A (kendi geçmişi) |
| `/Hatirlatmalar/Duzenle?yasliId=F` | A | A | E |
| `/Yaslilar/Detay/F` | A | A | E |
| `/Analiz`, `/Rapor?YasliId=F`, `/Bildirimler` (+ CSV) | A | A | E |
| `/Hesap/Bildirim` | E | A | E |
| `/Yonetim/Kullanicilar` | A | E | E |
| `/Yaslilar/Detay/M`, `/Rapor?YasliId=M`, `/Hatirlatmalar/Duzenle?yasliId=M` | A | **E** (sahiplik) | E |
| `/Aktiviteler/Gecmis?yasliId=M` | A | **E** | A (kendi geçmişi) |
| `/Privacy`, `/saglik` | A | A | A |

Giriş yapmamış kullanıcı yalnızca `/Privacy` ve `/saglik`'ı görür; gerisi giriş sayfasına yönlendirir.

**Mutasyon kontrolü ve bulgu.** `Rapor` sayfasından rol kısıtı (`[Authorize(Roles = …)]`) geçici olarak kaldırıldı. Matris kırıldı, yani test işe yarıyor. Asıl önemli olan neyin kırıldığıydı: yaşlı Ayşe, **başka bir yaşlının** (Mehmet) raporunu açabildi. Nedeni şu:
- Rapor servisi sahiplik kontrolünde "bakıcı kimliği yok" durumunu "yönetici, her şeyi görür" olarak yorumluyor.
- Yaşlı kullanıcının da bakıcı kimliği yok.

Bugün güvenli, çünkü rol kısıtı yerinde ve testle korunuyor. Ama tek savunma hattı bu. Bkz. § 6, "Yeniden yapsam".

### 2.2 Final senaryosu (tek akışta tüm modüller)

`FinalSenaryosu_AcilButondanRaporaKadarTumModuller`:

| Adım | Modül (hafta) | Doğrulanan |
|---|---|---|
| 1 | Bildirim tercihi (11) | Selin telefonunun ntfy konusunu kaydeder |
| 2 | Günlük durum (7) | Ayşe "çok kötü, ağrı 8" bildirir → anomali olayı |
| 3 | Acil buton + konum (9) | Konumlu acil → kritik olay, koordinat kayıtlı |
| 4 | Bildirim gönderimi (9) | Arka plan turu: adres çözülür, Selin'e "ACİL: Ayşe …" + adres gider; konusu olmayan Elif'in bildirimi "Atlandı" |
| 5 | Yakın paneli (11) | Selin olayı görür, "Gördüm" der → ilk tepki zamanı |
| 6 | Aktivite analizi (10) | Analiz kaydı oluşur (yapay zekâ kapalı → kural) |
| 7 | Hata yönetimi (14) | Gelecek zamanlı aktivite → aynı sayfada Türkçe iş kuralı mesajı (500 değil) |
| 8 | Rapor + geçmiş (12) | Raporda ortanca tepki süresi ve grafikler; bildirim CSV'sinde acil satırı |
| 9 | Olay yaşam döngüsü (8) | Çözüldü → listeden çıkar |
| 10 | Dağıtım (14) | `/saglik` → `Healthy`, sürüm alt bilgide |

Hafta 8'deki `DemoSenaryosu_HatirlatmadanOlayaVeCozumeKadar` testi de hatırlatma → onay → kaçırma olayı → çözüm zincirini kapsıyor. İkisi birlikte demo akışının tamamını koruyor.

### 2.3 Sürekli entegrasyon

`.github/workflows/ci.yml` her push'ta Windows üzerinde şunları yapar:
- Derleme
- 388 test
- `dotnet publish`

Gizli değer kullanmaz. Sonuçlar GitHub'da **Actions** sekmesindedir.

## 3. Demo betiği (10–12 dakika)

**Hazırlık (sunumdan önce)**
1. `dotnet run --project yaslibakimapp`. Veritabanı ve demo verisi kendiliğinden kurulur.
2. Tarayıcıda iki pencere açılır:
   - **Sol (telefon boyutu):** `ayse@ornek.test`.
   - **Sağ:** `selin@ornek.test` (parola `Demo1234`).
3. Telefonda ntfy uygulaması açılır, konu (ör. `selin-demo-2026`) abone olunur.
4. Selin → **Bildirim ayarları** sayfasında aynı konu kaydedilir ve **Test bildirimi gönder** düğmesine basılır. Telefona geldiği görülür.
5. Yedek: internet yoksa ntfy çalışmaz. O durumda bildirimin "Bekliyor / yeniden deneniyor" göründüğü **Bildirim geçmişi** gösterilir; uçtan uca testler çalıştırılır (`dotnet test --filter UctanUcaTestleri`).

**Akış**

| # | Ekran | Ne gösterilir | Ne söylenir |
|---|---|---|---|
| 1 | Giriş (mobil) | Büyük yazı, tek sütun | "Birincil kullanıcı yaşlı; arayüz telefona ve büyük dokunma alanına göre." |
| 2 | Ayşe → Panelim | Bugünkü hatırlatmalar, **✓ Yaptım / Atla** | "Hatırlatma onay penceresi var; zamanında yanıt yoksa 'kaçırıldı' olur ve yakına gider." |
| 3 | Ayşe → günlük durum | Ruh hali "kötü", ağrı 8 | "Kötü gün kuralı anomali olayı açar." |
| 4 | Ayşe → **ACİL YARDIM** | Konum izni → "Yakınlarınıza haber verildi" | "Alarm konumu beklemez; konum yoksa ev adresi gider." |
| 5 | Telefon | "ACİL: Ayşe …" + adres + harita bağlantısı | "Arka plan servisi 10 sn içinde gönderir; hata olursa artan beklemeyle 3 kez dener." |
| 6 | Selin → Genel bakış | Kırmızı rozet, durum kartı, olay listesi | "5 dakika kimse 'Gördüm' demezse tüm yakınlara tekrar gider." → **Gördüm** |
| 7 | Selin → Aktivite analizi | Kaynak (kural / yapay zekâ + kural), gerekçeler, öneri | "Modele yalnızca sayısal özet gider; çıktı doğrulanır, geçersizse kurala dönülür. Karar insanda." |
| 8 | Selin → Bakım raporu (30 gün) | İlaç uyumu, ruh hali, aktivite grafikleri, tepki süresi, **CSV** | "Eksik gün boşluk olarak görünür; uydurma veri yok." |
| 9 | Selin → başka yaşlının raporu (adres çubuğundan) | Erişim engellendi | "Yetki her istekte sunucuda denetlenir." |
| 10 | Terminal | `dotnet test` → 388 başarılı; GitHub Actions yeşil | "Her push'ta otomatik." |

## 4. Sunum akışı (8 slayt)

1. **Sorun:** yalnız yaşayan yaşlı; unutulan ilaç, fark edilmeyen kötüleşme, geç duyulan acil durum.
2. **Çözüm ve kullanıcılar:** yaşlı (hatırlatma, durum, acil), yakın/bakıcı (panel, bildirim, rapor), yönetici.
3. **Mimari:** dört katman, saf kural sınıfları, arayüz arkasındaki harici servisler. Bkz. [TeknikDokumantasyon.md](TeknikDokumantasyon.md#1-mimari-özet).
4. **Veri modeli:** 9 varlık, kısıtlar veritabanında da (CHECK, benzersiz indeks). Bkz. [ER-Diyagrami.md](ER-Diyagrami.md).
5. **Canlı demo** (§ 3).
6. **Yapay zekâ bileşeni:** neden kural + model, gizlilik, doğrulama, yedekleme.
7. **Kalite:** 388 test, piramit, kapsam, mutasyon kontrolleri, 21 hata ve nasıl bulundukları, CI.
8. **Dağıtım ve sonraki adımlar:** ortam değişkenleri, Docker, sağlık kontrolü; ölçeklendirme ve "yeniden yapsam" (§ 6).

## 5. Sürüm geçmişi

| Sürüm | Hafta | İçerik |
|---|---|---|
| `v0.1.0` | 8 | Ara sürüm: kimlik, hatırlatma, günlük durum, olaylar |
| `v0.2.0` | 9 | Konum ve ntfy bildirimi |
| `v0.3.0` | 10 | Yapay zekâ ile aktivite analizi, kural tabanlı anomali |
| `v0.4.0` | 11 | Yakın paneli, acil yükseltme |
| `v0.5.0` | 12 | Bakım raporu, grafikler, bildirim geçmişi |
| `v0.5.1` | 13 | Test ve hata ayıklama (düzeltme sürümü) |
| `v0.6.0` | 14 | Dokümantasyon, erişilebilirlik, dağıtım hazırlığı |
| `v1.0.0` | 15 | Final entegrasyon, CI, savunma |

Ayrıntı: [CHANGELOG.md](../CHANGELOG.md).

## 6. Sözlü sınav soruları (Hafta 15)

**Sistemi uçtan uca anlat.**
Bir yakın (bakıcı), yaşlı için ilaç hatırlatması tanımlar. Zamanı gelince hatırlatma yaşlının panelinde çıkar; yaşlı "Yaptım" ya da "Atla" der. Onay penceresi içinde yanıt yoksa dakikada bir çalışan arka plan işi dozu "kaçırıldı" yapar ve olay açar; art arda kaçırmada seviye yükselir. Yaşlı her gün ruh hali ve ağrısını bildirir; kötü gün ya da uzun sessizlik de olay açar. Acil butonda konum alınır ve her yakın için bir bildirim satırı yazılır. Gönderim işi 10 saniyede bir bu satırları alır, adresi çözer ve ntfy ile telefona gönderir; hata olursa yeniden dener. Yakın panelde olayı görür, "Gördüm" der (ilk tepki zamanı), sonra çözer. 5 dakika kimse görmezse acil tekrar gönderilir. Saatlik analiz işi son iki haftanın sayısal özetini önce kurala, yapay zekâ açıksa modele verir; model çıktısı doğrulanır. Rapor sayfası dönemsel uyum, durum, aktivite ve tepki sürelerini grafik ve CSV olarak verir. Tüm sayfalar giriş ister; yetki rol ve sahiplikle sunucuda denetlenir.

**Mimari kararların artı ve eksileri neler?**

| Karar | Artı | Eksi |
|---|---|---|
| Katmanlı mimari (4 proje) | Sorumluluk ayrımı; iş kuralı arayüzsüz test edilir; veri katmanı değişebilir | Küçük özellik için bile 3–4 dosya değişir; bazı Manager'lar ince bir geçiş katmanı |
| Razor Pages (SPA değil) | Tek dil, sunucuda yetki, JavaScript'siz çalışır, form + CSRF hazır | Canlı güncelleme yok (panel yenileme ile çözüldü); zengin etkileşim zor |
| Saf statik kural sınıfları | Hızlı, belirlenimci birim testi; kural tek yerde | Statik olduğu için değiştirilemez (her kural sabit); yapılandırılabilir eşik istenirse yeniden tasarım gerekir |
| EF Core + SQL Server, kısıtlar veritabanında da | Hatalı veri hiçbir yoldan girmez; migration ile sürümlü şema | Testlerde SQLite kullanılması farklılıkları gizledi (hata #15) |
| `BackgroundService` + veritabanı "giden kutusu" (Bildirim tablosu) | Ek altyapı yok; uygulama çökse de bildirim kaybolmaz, yeniden denenir | Birden çok örnekte iş tekrarlanır; zamanlama hassasiyeti dakika düzeyinde |
| ntfy (SMS/e-posta değil) | Ücretsiz, anlık, kurulum yok, kendi sunucusu kurulabilir | Konuyu bilen okur (gizlilik); yakının uygulama kurması gerekir |
| Grafikler sunucuda SVG | JavaScript kütüphanesi yok, yazdırılır, testle doğrulanır | Etkileşim sınırlı (yalnızca üzerine gelince başlık) |
| `TimeProvider` ile saat | Zamana bağlı her kural test edilir ("5 dk sonra") | Her serviste ek bağımlılık |

**Yapay zekâyı nerede ve neden kullandın?**
İki ayrı yerde:
1. **Üründe:** haftalık aktivite örüntüsünü yorumlamak için (Claude API).
   - *Neden:* kural "ağrı 1'den 8'e çıktı" der. Model birkaç sinyali birlikte yorumlayıp yakının anlayacağı bir gerekçe ve somut öneri yazar.
   - *Sınırlar:* Modele kişisel veri gitmez, yalnızca sayısal özet. Çıktı JSON şemasıyla istenir ve doğrulanır; gerekçe yalnızca var olan alanlara dayanabilir. Hata ya da geçersiz yanıtta kural sonucu kullanılır. Sistem yalnızca uyarır, karar insanda. Anahtar yoksa kural tabanlı çalışır.
   - Ayrıntı: [YapayZekaBileseni.md](YapayZekaBileseni.md).
2. **Geliştirmede:** kod ve test taslağı, uç değer fikirleri, belge taslakları için. Her hafta [YapayZekaGunlugu.md](YapayZekaGunlugu.md)'ne ne istendiği, ne değiştirildiği ve nasıl doğrulandığı yazıldı. Önemli bir ders: yapay zekânın taslakları güvenilir değildi. Uydurulmuş metot adı, yanlış deneme sayısı, gerçeğe uymayan gizlilik iddiası, yanlış karşıtlık oranı gibi hatalar ancak kodla karşılaştırınca yakalandı. Testlerde de "yanlışlıkla geçen test" iki kez görüldü (Hafta 13 SQLite, Hafta 14 kültür). Bu yüzden önemli testler düzeltme geri alınarak (mutasyon) kontrol edildi.

**Sistem nasıl ölçeklenir?**
Bugünkü hâli tek sunucuda yüzlerce yaşlı için yeterli; sorgular indeksli, bildirim tablosu 180 günde temizleniyor. Büyürken sırayla şunlar yapılır:
1. **Çok örnek:** oturum anahtarları zaten paylaşılan klasöre yazılabiliyor ve oturum çerezde (durumsuz). Arka plan işleri tek örnekte çalıştırılmalı ya da dağıtık kilitle korunmalı; yoksa aynı bildirim iki kez gider.
2. **Bildirim gönderimi:** veritabanı "giden kutusu" yerine kuyruk (Azure Service Bus, RabbitMQ) ve ayrı bir gönderici süreç.
3. **Veritabanı:** okuma ağırlıklı rapor sorguları için önbellek ya da okuma kopyası; olay ve aktivite tablolarında tarih bölümleme.
4. **Gerçek zamanlı panel:** 60 saniyelik sayfa yenileme yerine SignalR.
5. **Koruma:** IP tabanlı hız sınırlama, giriş denemelerine gecikme.
6. **Yapay zekâ maliyeti:** analiz zaten yalnızca bayatlamış yaşlılar için saatte bir. Büyük ölçekte toplu (batch) istek ve önbellek.

**Yeniden yapsan neyi farklı yapardın?**
1. **Erişim kontrolünü tek yerde zorunlu kılardım.** Bugün sahiplik "bakıcı kimliği yoksa yönetici" varsayımıyla serviste, rol ise sayfada denetleniyor. Final testindeki mutasyon, rol kısıtı unutulursa yaşlının başka yaşlıların raporunu görebileceğini gösterdi. Servislere `bakiciId` yerine rolü ve kimliği taşıyan bir "erişim" nesnesi verirdim; servis rolü kendisi denetlerdi.
2. **Testleri baştan gerçek SQL Server'la çalıştırırdım** (Testcontainers). SQLite, negatif OFFSET hatasını (#15) gizledi.
3. **Kültürü, saat dilimini ve kullanıcı hata tipini ilk hafta sabitlerdim.** Üçü de sonradan bulundu ve gizli hataları ortaya çıkardı (#17–#21).
4. **CI'yı ilk hafta kurardım.** Testler her push'ta çalışsaydı sorunlar daha erken görünürdü.
5. **Yönetici ekranlarını** (yaşlı hesabı açma, bakıcı atama) tamamlardım. Bugün bu işlemler yalnızca örnek veriyle yapılıyor.

## Bilinen sınırlar (final)

- Yönetici arayüzünden yaşlı ekleme ve bakıcı atama yok (örnek veri / SQL ile).
- Docker dosyaları bu makinede denenmedi ([Kurulum.md](Kurulum.md#33-docker)).
- Gerçek ntfy ve Claude API çağrıları ne otomatik testlerde (sahte istemciler) ne de elle denendi; gerçek Nominatim Hafta 9'da LocalDB ile elle denendi. Demodan önce ntfy test bildirimi mutlaka denenmeli (§ 3, hazırlık 4).
- Arka plan işleri çok örnekte tekrarlanır.
- IP tabanlı hız sınırlama yok.
- Ekran okuyucuyla uçtan uca deneme yapılmadı.

Yapay zekâ kullanımı: [YapayZekaGunlugu.md](YapayZekaGunlugu.md#hafta-15-ayrıntısı).
