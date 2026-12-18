# Değişiklik Günlüğü

Biçim [Keep a Changelog](https://keepachangelog.com/tr-TR/1.1.0/), sürümleme [Semantic Versioning](https://semver.org/lang/tr/) kurallarına uyar.
`0.x` sürümleri ilk geliştirme aşamasıdır: veri modeli ve arayüz henüz kararlı değildir.

## [1.0.0] - 2026-12-18 (Hafta 15: Final entegrasyon ve savunma)

İlk kararlı sürüm. Hafta 3–14'te geliştirilen tüm modüller birlikte doğrulandı.

### Eklendi
- Final entegrasyon testleri (35): 3 rol × 17 adres yetki matrisi, girişsiz erişim ve Hafta 7–14'ü tek akışta zincirleyen final senaryosu (toplam 388 test). Matris gerçek uygulamada (LocalDB) da çalıştırıldı ve sonuçlar 19 satırın 19'unda aynı çıktı.
- Sürekli entegrasyon: GitHub Actions ile her push'ta derleme, test ve yayın çıktısı (`.github/workflows/ci.yml`).
- [Savunma belgesi](docs/Savunma.md): demo betiği, sunum akışı, mimari kararların artı/eksileri, ölçeklendirme, "yeniden yapsam".

### Bilinen sınırlar
- Rapor ve benzeri sayfalarda yaşlının başka yaşlıların verisini görmesini yalnızca sayfadaki rol kısıtı engelliyor (servis "bakıcı kimliği yok" durumunu yönetici sayıyor). Kısıt testle korunuyor; servis düzeyinde ikinci bir kontrol sonraki sürüm için not edildi.
- Yönetici arayüzünden yaşlı ekleme ve bakıcı atama yok; Docker dosyaları denenmedi; gerçek ntfy ve Claude çağrıları denenmedi.

## [0.6.0] - 2026-12-18 (Hafta 14: Dokümantasyon, arayüz iyileştirme, dağıtım hazırlığı)

### Eklendi
- Dağıtım: `appsettings.Production.json` (bağlantı dizesi bilerek boş; ortam değişkeninden gelir), `Dockerfile` (çok aşamalı, root olmayan kullanıcı, `TZ=Europe/Istanbul`), `docker-compose.yml`, `.env.example`, `.dockerignore`.
- `/saglik` sağlık kontrolü (veritabanı bağlantısı; ayrıntı vermez).
- Bağlantı dizesi yoksa açılışta anlaşılır mesajla durma.
- İsteğe bağlı açılışta migration (`Veritabani__OtomatikMigration`); örnek veri canlıda hiçbir zaman yüklenmez.
- Kalıcı oturum anahtarları (`VeriKoruma__AnahtarKlasoru`): yeniden başlatmada oturumlar düşmez.
- Türkçe durum sayfası (404/400), Türkçe hata sayfası, gerçek içerikli gizlilik sayfası.
- Erişilebilirlik: "İçeriğe geç" bağlantısı, belirgin klavye odağı, menüde `aria-current`, Türkçe menü etiketleri, uyarılarda `role`, mobilde 16px yazı, hareket azaltma.
- `IsKuraliHatasi`: kullanıcıya gösterilen tek hata tipi; sayfalar artık .NET'in teknik hatalarını yakalamaz.
- Dokümanlar: [kurulum ve dağıtım](docs/Kurulum.md), [teknik dokümantasyon](docs/TeknikDokumantasyon.md), [erişilebilirlik](docs/Erisilebilirlik.md).
- 7 test (toplam 353).

### Düzeltildi
- Aktivite geçmişinde takvimin ilk/son günü seçilince kullanıcıya İngilizce taşma mesajı gösteriliyordu (#19, #20).
- Gün adları ve sayı biçimi sunucunun diline bağlıydı; İngilizce/Linux sunucuda İngilizce çıkacaktı (#21).
- `appsettings.Development.json` yayın çıktısına giriyordu.

## [0.5.1] - 2026-12-17 (Hafta 13: Test ve hata ayıklama)

### Düzeltildi
- Bildirim geçmişinde çok büyük sayfa numarası (`int.MaxValue`) SQL Server'da 500 veriyordu: `(sayfa − 1) × 50` taşıp negatif OFFSET oluyordu. Testler SQLite'ta çalıştığı için görünmüyordu. Ayrıntı: [docs/HataAyiklamaRaporu.md](docs/HataAyiklamaRaporu.md).
- Bildirim geçmişinde bitiş tarihi 31.12.9999 seçilince kullanıcı teknik bir hata mesajı görüyordu.
- Bildirim geçmişi sayfası programlama hatalarını (ör. `ArgumentOutOfRangeException`) kullanıcıya doğrulama mesajı olarak gösteriyordu; artık yalnızca iş katmanının doğrulama hataları gösterilir.
- Aktivite geçmişinde bitiş tarihi 01.01.0001 seçilince sayfa 500 veriyordu.

### Eklendi
- 24 test (toplam 346): uç değerler (sayfa, tarih, kimlik, dönem), beş arka plan servisinin hata dayanıklılığı, depo düzeyinde negatif atlama koruması, kullanılmayan yaşlı araması.
- Kod kapsamı ayarları (`YasliBakim.Tests/coverlet.runsettings`): satır %98,1, dal %90,6 (migration'lar hariç).
- Dokümanlar: [test sonuç raporu](docs/TestRaporu.md), [düzeltilen hata listesi](docs/HataListesi.md), [hata ayıklama raporu](docs/HataAyiklamaRaporu.md).

## [0.5.0] - 2026-12-17 (Hafta 12: Bakım raporu ve bildirimler)

### Eklendi
- **Dönemsel bakım raporu** (`/Rapor`, yönetici ve bakıcı): son 7 / 30 / 90 gün; ilaç ve hatırlatma uyumu, ortalama ağrı ve ruh hali, günlük aktivite, olay sayıları, ortanca tepki ve çözülme süresi; hepsi önceki aynı uzunluktaki dönemle karşılaştırmalı.
- **Grafikler** (sunucuda üretilen SVG, JavaScript yok): günlük ilaç uyumu, ağrı, ruh hali (çizgi), aktivite dakikası (sütun), olay ve aktivite türleri (yatay çubuk). Eksik gün boşluk olarak çizilir; her grafiğin tablo karşılığı var.
- **Verinin sınırları** uyarıları: kayıtsız gün sayısı, planlanmış doz yokluğu, karşılaştırılamayan önceki dönem, tepki süresine girmeyen olaylar.
- **Bildirim geçmişi** (`/Bildirimler`): yaşlı, durum, tarih süzgeci; sayfalama; tekrar (yükseltme) rozeti.
- **Dışa aktarma:** rapor ve bildirim geçmişi CSV (`;`, UTF-8 BOM, formül enjeksiyonu koruması); rapor için yazdırma / PDF görünümü.
- **Zamanlanmış temizlik:** `BildirimTemizlikServisi` her gün 180 günden eski, işlemi bitmiş bildirimleri siler.
- `Olay.GorulmeZamani` (ilk tepki anı); migration `BakimRaporu` (`CK_Olay_GorulmeZamani`, `IX_Bildirim_Olusturma`).
- 43 yeni test (toplam 322): hesaplar ve sınırlar, eksik veri, CSV, SVG, saklama, sahiplik, sayfalama, sayfalar, uçtan uca Hafta 12 adımı.
- Doküman: [docs/BakimRaporu.md](docs/BakimRaporu.md).

### Düzeltildi
- Bildirim kayıtlarının oluşturulma zamanı uygulama saati (`TimeProvider`) yerine `DateTime.Now` ile yazılıyordu.

## [0.4.0] - 2026-12-17 (Hafta 11: İleri modül – yakın paneli ve acil durum)

### Eklendi
- **Yakın paneli:** Genel Bakış'ın başında her yaşlı için durum kartı (Acil / Dikkat / İzlenmeli / İyi; renk + simge + metin), son yaşam belirtisi ("3 saat önce"), açık olay sayısı ve son analiz düzeyi. Kartlar en kötüden iyiye sıralanır.
- Menüde **açık olay rozeti** (acil varsa kırmızı; ekran okuyucu metniyle).
- Panelin **kendiliğinden yenilenmesi** (60 sn; olay seçiliyken, bir alana yazılırken ya da sekme arka plandayken yenilemez; anahtarla kapatılabilir).
- **Acil yükseltme:** acil olay 5 dakika içinde hiçbir yakın tarafından "Gördüm" denmezse tüm yakınlara bir kez "TEKRAR – ACİL" bildirimi.
- **Bildirim tercihi:** her yakın "hangi seviyeden itibaren bildirilsin" seçer; acil buton tercihten bağımsız her zaman bildirilir.
- Acil buton dışındaki olaylar (kaçırılan ilaç, sessizlik, kötü gün, aktivite analizi) artık yakınlara da bildirilir: arka plan servisi her turda planla → yükselt → gönder.
- Migration `YakinPaneliVeAcilDurum`: `Olay.BildirimPlanlandi`, `Olay.YukseltmeZamani`, `Bakici.EnAzBildirimSeviyesi` (CHECK `CK_Bakici_BildirimSeviyesi`), `Bildirim.YukseltmeMi`, süzgeçli indeks `IX_Olay_BildirimPlanlanmamis`. Mevcut olaylar "planlandı" sayılır (geçmiş olaylar için toplu bildirim gitmez).
- 37 yeni test (toplam 279): kurallar, planlama, yükseltme sınırları, tercih doğrulaması (servis + veritabanı + sayfa), kart/rozet sahipliği, uçtan uca Hafta 11 adımı.
- Doküman: [docs/YakinPaneli.md](docs/YakinPaneli.md).

### Değişti
- `BildirimManager` olay deposunu da alır; `IBildirimService`'e `OlayBildirimleriniPlanlaAsync`, `AcilYukseltmeleriIsleAsync`, `TercihGetirAsync`, `TercihGuncelleAsync` eklendi.

## [0.3.0] - 2026-12-17 (Hafta 10: Yapay zekâ bileşeni – aktivite anomali tespiti)

### Eklendi
- **Aktivite analizi** (yapay zekâ bileşeni): her yaşlının son 7 günü önceki 7 günle karşılaştırılır (ilaç uyumu, ağrı, ruh hali, aktivite süresi, durum bildirme sıklığı).
  - Anonim sayısal özet → sabit eşikli **kural sinyalleri** → **Claude API** (resmî `Anthropic` C# SDK'sı, `claude-opus-5-5`, yapılandırılmış JSON çıktı, sunucu taraflı yedek model).
  - Model çıktısı **doğrulanır**: biçim, sözlük, iç tutarlılık, dayanak (verisi olmayan ölçüye gerekçe yazılamaz), güvenlik (ilaç/doz önerisi reddedilir). Geçersiz/boş yanıtta, zaman aşımında, retde kural sonucu kullanılır (`YedekKural`).
  - Birleştirme: model kuraldan en çok bir düzey farklı olabilir, kural "Yüksek" ise düşüremez. Sonuç Orta/Yüksek ise "Aktivite örüntüsü değişti" olayı (7 günde bir).
  - Veri yetersizse (son 7 günde 3 günden az kayıt) model çağrılmaz.
  - `AktiviteAnalizleri` tablosu: özet, kural/model düzeyi, ham yanıt, hata nedeni, model adı. `AktiviteAnalizServisi` saatte bir; yaşlı başına günde en çok bir analiz.
  - **Aktivite analizi** sayfası (bakıcı kendi yaşlıları, yönetici hepsi): sonuç, kaynak, gerekçeler, öneri, "Şimdi analiz et".
  - API anahtarı yalnızca `dotnet user-secrets` (`YapayZeka:ApiKey`) ya da `ANTHROPIC_API_KEY`; yoksa bileşen kapalı, analiz kuralla sürer.
- **Uzun sessizlik** olayı (`OlayTuru.Sessizlik`): 12 saattir kayıt/giriş yoksa gündüz (09:00–21:00) Yüksek seviyeli olay; dönem başına tek olay (`SessizlikKontrolServisi`, 10 dk).
- **Seviye yükseltme:** art arda 3. alınmayan ilaç dozu Kritik.
- Genel Bakış'ta **olay filtresi** (yaşlı, tür, en az seviye) ve **toplu kapatma** (biri bile bakıcıya ait değilse hiçbiri kapatılmaz).
- Migration `AktiviteAnalizi`. 81 yeni test (toplam 242): kurallar, doğrulama (19 geçersiz yanıt türü), sahte model ile servis, sahte HTTP ile Claude istemcisi, sayfa yetkisi, uçtan uca Hafta 10 adımları.
- Dokümanlar: [docs/YapayZekaBileseni.md](docs/YapayZekaBileseni.md), [docs/Anomali.md](docs/Anomali.md); yapay zekâ kullanım günlüğüne istem ve örnek çıktılar.

### Değişti
- `IOlayService.AcikOlaylarAsync` / `IOlayRepository.GetAcikOlaylarAsync` isteğe bağlı filtre parametreleri alır.
- Kaçırılan hatırlatmalar eskiden yeniye sırayla işlenir.

## [0.2.0] - 2026-12-17 (Hafta 9: Harici API entegrasyonu)

### Eklendi
- Acil butonda **konum**: tarayıcının Geolocation API'si (en çok 5 sn; izin yoksa konumsuz devam). Olaya `Enlem`, `Boylam`, `KonumDogrulugu`, `Adres`.
- **Ters kodlama** (koordinat → adres): OpenStreetMap Nominatim REST API (`User-Agent`, saniyede en fazla 1 istek, 5 sn zaman aşımı).
- Yakınlara **anlık bildirim**: ntfy REST API (JSON gövde, isteğe bağlı Bearer token). Giden kutusu (`Bildirimler` tablosu) + `BildirimGondericiServisi` (10 sn).
- Hata yönetimi: geçici/kalıcı ayrımı, en fazla 3 deneme, katlanarak artan bekleme, 429'da `Retry-After`.
- Bakıcı için **Bildirim ayarları** sayfası (konu adı + test bildirimi). Genel Bakış'ta konum, "Haritada aç" ve bildirim durumu.
- Gizli anahtar `appsettings.json` dışında: `dotnet user-secrets` / `Bildirim__Ntfy__Token` ortam değişkeni.
- Migration `KonumVeBildirim` (CHECK: `CK_Olay_Konum`, `CK_Bildirim_Deneme`, `CK_Bildirim_Gonderim`). 35 yeni test (toplam 161).

### Değişti
- `IOlayService.AcilButonAsync` isteğe bağlı `KonumBilgisi` alır; 5 dk içindeki ikinci basış mevcut olaya eksik konumu ekler.
- Bakıcı silinirken aldığı bildirimlerin geçmişi korunur (alıcı alanı NULL).

### Düzeltildi
- Hiçbir yakının bildirim konusu yoksa adres de çözümlenmiyordu (canlı denemede bulundu).

## [0.1.0] - 2026-11-12 (Ara sürüm / vize)

Hafta 3–8 çalışmalarının entegre edilmiş ilk çalışan sürümü.

### Eklendi
- Katmanlı mimari: Sunum (Razor Pages), İş, Veri Erişim (EF Core), Varlıklar (Hafta 3).
- Veritabanı şeması, kısıtlar, indeksler, sentetik örnek veri, CRUD katmanı (Hafta 4).
- Giriş/kayıt, PBKDF2 parola hash'i, Yönetici/Bakıcı/Yaşlı rolleri, hesap kilidi, sahiplik kontrolü (Hafta 5).
- İlaç/aktivite hatırlatma: tekrar kuralları, yaşlı paneli, kaçırılan doz servisi, uyum özeti, alarm (Hafta 6).
- Günlük durum ve aktivite kaydı, geçmiş ekranı, kötü günde anomali olayı, erişilebilir arayüz (Hafta 7).
- Yakın panelinde olaylar için **Gördüm** ve **Çözüldü** işlemleri (Hafta 8).
- Uçtan uca demo senaryosu testi (`UctanUcaTestleri`), olay testleri (`OlayTestleri`).
- Sayfa altında sürüm bilgisi; ortak sürüm `Directory.Build.props`.

### Değişti
- `OlayManager` saati `TimeProvider`'dan alır; `CozulduIsaretleAsync` artık bakıcı Id'si ister.
- Olay türü, seviyesi ve durumu ekranda Türkçe adlarıyla ve seviye rozetiyle gösterilir.

### Düzeltildi
- Olay görüldü/çözüldü işaretlenirken bakıcının yaşlıya atanmış olduğu kontrol edilmiyordu (IDOR).
- Acil butona art arda basmak her seferinde yeni kritik alarm açıyordu; 5 dakika içinde açık acil olay varsa yenisi açılmaz.
- Acil olay ve çözülme zamanı uygulama saatinden bağımsız `DateTime.Now` ile yazılıyordu.

[1.0.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v1.0.0
[0.6.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.6.0
[0.5.1]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.5.1
[0.5.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.5.0
[0.4.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.4.0
[0.3.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.3.0
[0.2.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.2.0
[0.1.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.1.0
