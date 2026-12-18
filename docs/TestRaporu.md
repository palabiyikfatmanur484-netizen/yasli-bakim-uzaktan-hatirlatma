# Test Sonuç Raporu (Hafta 13)

Sürüm `0.5.1` · Tarih 17.12.2026 · Ortam: Windows 11, .NET 10, xUnit 2.9, bellekte SQLite (testler), SQL Server LocalDB (elle deneme)

> **Güncelleme (Hafta 15):** toplam test 388. Hafta 14'te +7 (dağıtım, kültür, takvim uçları), Hafta 15'te +35 (yetki matrisi, final senaryosu: [Savunma.md](Savunma.md#2-final-entegrasyon-doğrulaması)). Aşağıdaki tablo ve kapsam ölçümü Hafta 13 sonudur.

## Sonuç

| | |
|---|---|
| Toplam test | **346** (Hafta 12 sonunda 322; bu hafta +24) |
| Geçen / kalan / atlanan | **346 / 0 / 0** |
| Süre | ~13 sn (tüm test takımı, tek komut) |
| Satır kapsamı | **%98,1** (1.536 / 1.566 satır) |
| Dal kapsamı | **%90,6** (569 / 628 dal) |
| Bu hafta bulunan ve düzeltilen hata | 4 (bkz. [Hata listesi](HataListesi.md) #15–#18) |

```bash
dotnet test YasliBakim.slnx                                   # tüm testler
dotnet test YasliBakim.slnx --filter UctanUcaTestleri         # yalnızca uçtan uca senaryo
dotnet test YasliBakim.slnx -s YasliBakim.Tests/coverlet.runsettings --collect:"XPlat Code Coverage"   # kapsam
```

Kapsam çıktısı `TestResults/<guid>/coverage.cobertura.xml` dosyasına yazılır (Cobertura biçimi; ReportGenerator ya da VS Code "Coverage Gutters" ile görüntülenebilir).

## Test piramidi

| Seviye | Ne test edilir | Araç | Sınıf sayısı | Test sayısı | Pay |
|---|---|---|---|---|---|
| **Birim** | Tek kural, saf fonksiyon; veritabanı ve ağ yok | xUnit, `SabitSaat`, sahte HTTP işleyici | 4 | **61** | %18 |
| **Bileşen / entegrasyon** | Servis + gerçek şema (FK, CHECK, indeks), sahte dış servisler | Bellekte SQLite (`TestVeritabani`) | 11 | **216** | %62 |
| **Sayfa (HTTP)** | Giriş, rol, sahiplik, form doğrulama, CSRF, durum kodu | `WebApplicationFactory` (`UygulamaFabrikasi`) | 9 | **62** | %18 |
| **Uçtan uca** | Haftalara yayılan kullanıcı senaryosu (yaşlı → sistem → yakın) | Aynı, birden çok kullanıcıyla | 1 | **7** | %2 |

Sınıflandırma test sınıfı düzeyinde yapıldı. Bileşen sınıflarının içinde saf kural testleri de var (ör. `AktiviteAnalizTestleri`'nde doğrulama kuralları). Gerçek birim test sayısı 61'den fazladır; 61 alt sınırdır.

**Piramit neden bu şekilde?** Klasik piramitte en geniş katman birim testidir. Bu projede en geniş katman bileşen testleri, çünkü iş kurallarının önemli bir kısmı veritabanında: CHECK kısıtları, ilişkiler, silme davranışları, "yalnızca atanmış bakıcının yaşlıları" gibi sorgu süzgeçleri. Bunlar ancak gerçek bir şemaya karşı test edilebilir. Bellekte SQLite bunu hızlı yapıyor: 216 test birkaç saniyede bitiyor. Saf kurallar (dönem hesabı, yükseltme, rapor formülleri, CSV, SVG) ise ayrı `static` sınıflarda tutuldu ve birim düzeyinde test ediliyor. Uçtan uca testler az ama her biri bir haftanın modülünü bir öncekilerle birlikte çalıştırıyor.

| Uçtan uca adım | Kapsadığı modüller |
|---|---|
| `DemoSenaryosu_HatirlatmadanOlayaVeCozumeKadar` (Hafta 8) | Kimlik, hatırlatma, günlük durum, olay, yakın paneli |
| `Olay_YalnizcaAtanmisBakiciIsaretler_...` (Hafta 8) | Rol ve sahiplik (IDOR düzeltmesi) |
| `Hafta10_...` (2) | Sessizlik, filtre, toplu kapatma; yapay zekâ analizi (sahte model) |
| `Hafta11_...` | Acil yükseltme, panel kartı, rozet |
| `Hafta12_...` | Bildirim gönderimi (sahte ntfy), geçmiş, rapor, CSV |
| `SurumSayfaAltindaGorunur` | Sürüm bilgisi |

## Kod kapsamı

Ölçüm `coverlet` ile yapıldı. EF Core migration'ları (otomatik üretilen, binlerce satır) ve derleyicinin ürettiği kod ölçüme katılmadı ([`coverlet.runsettings`](../YasliBakim.Tests/coverlet.runsettings)). Katılsaydı veri erişim katmanı %8 görünürdü; o sayı test kalitesi hakkında hiçbir şey söylemezdi.

| Katman | Satır | Dal | Not |
|---|---|---|---|
| `YasliBakim.Business` | %98,0 | %91,0 | Kurallar ve servisler |
| `YasliBakim.DataAccess` | %99,7 | %100 | Depolar ve DbContext yapılandırması |
| `YasliBakim.Entities` | %100 | %62,5 | Dal eksikleri `[Display]` okuma uzantısının yansıma yollarında |
| `yaslibakimapp` | %96,4 | %90,0 | Sayfalar, entegrasyonlar, arka plan servisleri |
| **Toplam** | **%98,1** | **%90,6** | |

**Kapsam bu hafta nasıl kullanıldı?** Ölçüm hedef olarak değil, nereye bakılacağını gösteren bir harita olarak kullanıldı:

| Kapsamda görülen boşluk | Ne yapıldı |
|---|---|
| Beş arka plan servisi %0 (test sunucusunda kasıtlı kapalılar) | `ArkaPlanServisTestleri`: tek bir genel sahte (`DispatchProxy`) ile beşi de çalıştırıldı. Açılışta ilk tur hemen çalışıyor, tur hatasında servis çökmüyor ve hata günlüğe yazılıyor, durdurma temiz bitiyor |
| `YasliManager.AraAsync` / `EfYasliRepository.AraAsync` %0 | Arayüzde hiç kullanılmıyor (ölü kod). Test eklendi; kaldırma kararı Hafta 14'e bırakıldı |
| Hafta 12 sayfaları %100'e yakın | Kapsam yüksek olduğu hâlde uç değerlerle denendi: **3 gerçek hata** bulundu (#15, #16, #18) |

**Hâlâ kapsanmayan (bilerek):** `Error`, `Privacy`, `Cikis`, `ErisimEngellendi` sayfa modelleri (boş ya da tek satırlık; içerikleri sayfa testlerinde yönlendirme olarak dolaylı görülüyor), `Program.cs` yapılandırması (her HTTP testi çalıştırıyor ama satır olarak ölçülmüyor).

## Neden %100 kapsam hedeflenmez?

1. **Kapsam bir satırın çalıştığını gösterir, doğru çalıştığını göstermez.** Hafta 13'teki dört hatanın hepsi %98 kapsamlı kodda bulundu: satırlar çalışıyordu, ama `int.MaxValue` ya da `9999-12-31` ile çalıştırılmamışlardı.
2. **Son yüzdeler pahalı ve değersizdir.** Kalan satırlar boş sayfa modelleri ve çerçeve yapılandırması; bunları test etmek çerçevenin kendisini test etmek olur.
3. **Sayıyı hedef yapmak testleri bozar.** "%100 olsun" baskısı, hiçbir şey doğrulamayan (assert'siz) testler yazdırır. Bu projede her hafta **mutasyon kontrolü** yapıldı: kod bilerek bozuldu ve testlerin kırıldığı görüldü. Bu, kapsamdan daha güçlü bir kanıttır.

| Hafta | Bilerek bozulan kural | Kırılan test |
|---|---|---|
| 10 | Model "Yüksek" kural sonucunu düşürebilsin | 2 |
| 10 | Dayanak denetimi (verisi olmayan ölçüye gerekçe) kapalı | 1 |
| 11 | "Acil buton tercihten bağımsız her zaman bildirilir" kaldırıldı | 1 |
| 11 | Yükseltme sorgusundan `Durum == Açık` kaldırıldı | 1 |
| 12 | Kayıtsız günün aktivitesi 0 sayıldı | 2 |
| 12 | CSV formül enjeksiyonu koruması kaldırıldı | 5 |

## Sınır ve hata senaryoları (bu hafta eklenenler)

| Senaryo | Girdi | Beklenen | Sonuç |
|---|---|---|---|
| Çok büyük sayfa numarası | `Sayfa=2147483647`, `int.MaxValue/50+2` | Son sayfa, 500 değil | Düzeltildi (#15) |
| Negatif / sıfır / sayı olmayan sayfa | `-5`, `0`, `abc`, `int.MinValue` | İlk sayfa | ✓ |
| Takvimin son günü | `Bitis=9999-12-31` (sayfa ve CSV) | Üst sınır yok | Düzeltildi (#16) |
| Takvimin ilk günü | `Bitis=0001-01-01` (aktivite geçmişi) | Sayfa açılır | Düzeltildi (#18) |
| Çok geniş aralık | `0001-01-01 … 9999-12-31` | Doğrulama mesajı ya da sonuç, 500 değil | ✓ |
| Geçersiz tarih | `2026-13-45` | 500 değil | ✓ |
| Tanımsız enum | `Tur=99`, `Durum=abc` | Doğrulama mesajı | ✓ |
| Olmayan kayıt | `YasliId=999999` (rapor, CSV) | 404 | ✓ |
| Bozuk sayı | `YasliId=abc`, `Gun=2147483647` | 400 ya da varsayılan | ✓ |
| Depoya negatif atlama | `atla=-100`, `al=0` | `ArgumentOutOfRangeException` (SQL Server gibi) | ✓ |
| Arka plan turu hata verir | Sahte servis istisna fırlatır | Servis çalışmaya devam eder, hata günlükte | ✓ (5 servis) |

Önceki haftalardan sınır testleri: ay sonu tekrarı (31 Ocak → 28 Şubat), onay penceresi (1 saat önce açılır, 2 saat sonra kapanır), zamanında alma sınırı (30. dakika), gündüz saatleri (09:00 / 21:00), 5. dakikada yükseltme (4:59 / 5:00), saklama süresi (180. / 181. gün), dönem sınırı (bir saniye önce / tam sınır), 5 hatalı parolada hesap kilidi, aralık dışı ağrı (−1, 11) ve süre (0, 481 dk). Hafta 9'un harici servis senaryoları (konum, adres, bildirim) uçtan uca değil, sayfa ve bileşen testlerinde (`KonumBildirimSayfaTestleri`, `BildirimTestleri`, `EntegrasyonTestleri`).

## Birim ve entegrasyon testi farkı (projeden örnekle)

| | Birim | Entegrasyon (bileşen) |
|---|---|---|
| Örnek | `BakimRaporuKurallari.Ortanca([10, 1, 3, 2]) == 2.5` | `RaporManager` + SQLite: Ayşe'nin 7 dozundan 5'i alınmış → %71,4; başka yaşlının aktivitesi rapora girmiyor |
| Neyi yakalar | Formül hatası | Yanlış sorgu süzgeci, eksik `Include`, kısıt ihlali, sahiplik açığı |
| Hız | Mikrosaniye | Milisaniye |
| Bağımlılık | Yok | Veritabanı şeması, DI |

## Test edilmeyenler / bilinen sınırlar

- **Gerçek ntfy ve Claude API çağrısı** otomatik testte yok (sahte HTTP işleyici ve sahte model kullanılıyor). ntfy ve Nominatim Hafta 9'da elle denendi; Claude API anahtarı tanımlı olmadığı için gerçek modelle denenmedi.
- **Tarayıcı tarafı JavaScript** (konum alma, panelin kendiliğinden yenilenmesi, yazdır düğmesi) otomatik testte yok; elle denendi. Playwright gibi bir araç sonraki adım olabilir.
- **Görsel doğruluk** (grafiklerin görünümü) Edge ile alınan ekran görüntüsüyle kontrol edildi, otomatik değil.
- **SQLite ile SQL Server farkı:** testler SQLite'ta çalışıyor. #15 bu farkın arkasına saklanmıştı. Kritik kısıtlar kodda açıkça uygulanarak ve her hafta LocalDB'de çalıştırılarak azaltılıyor.
- **Yük / eşzamanlılık testi** yok (iki yakının aynı olayı aynı anda kapatması gibi durumlar servis düzeyinde "atla" kuralıyla ele alındı, ama yük altında ölçülmedi).

## Sözlü sınav soruları

**Birim testi ile entegrasyon testi farkı nedir?**
Birim testi tek bir kuralı dış bağımlılık olmadan dener: `Ortanca([10,1,3,2]) == 2,5` gibi. Entegrasyon testi parçaları birlikte dener: servis + gerçek şema + DI. Örneğin "başka yaşlının aktivitesi rapora girmiyor" ya da "veritabanı tepki zamanının olaydan önce olmasını reddediyor". Birim testi formül hatasını yakalar; entegrasyon testi yanlış süzgeci, eksik ilişkiyi, kısıt ihlalini ve sahiplik açığını yakalar.

**Hangi senaryoları test ettin?**
Dört katmanda: kurallar (dönem, yükseltme, uyum, CSV, SVG), servis + veritabanı (CRUD, kısıtlar, sahiplik, bildirim kuyruğu, saklama), sayfalar (rol, sahiplik, form doğrulama, CSRF, durum kodları), uçtan uca (yaşlı acil butona basar → yakına bildirim → panel → rapor). Her modülde "mutlu yol"un yanında yetkisiz erişim, geçersiz girdi ve sınır değerleri var. Harici servisler (ntfy, Nominatim, Claude) sahte HTTP işleyiciyle, hata yanıtları dahil.

**Bir sınır durumu örneği?**
Bildirim geçmişinde sayfa numarası `int.MaxValue`: `(sayfa − 1) × 50` taşıp −100 oluyordu ve SQL Server negatif OFFSET'i reddettiği için sayfa 500 veriyordu. Ya da acil yükseltmenin 4 dk 59 sn'de olmaması, tam 5 dakikada olması. Sınır değeri, kuralın değiştiği noktanın iki yanıdır.

**Bir hatayı nasıl ayıkladın?**
[Hata Ayıklama Raporu](HataAyiklamaRaporu.md): uç değer testi geçti → hipotez (int taşması) hesapla doğrulandı → gerçek veritabanında (LocalDB) 500 görüldü, günlükte "OFFSET may not be negative" → testin neden geçtiği anlaşıldı (SQLite negatif OFFSET'i 0 sayıyor) → depoya SQL Server'ın kuralı eklendi ve test kırmızıya döndü → düzeltme (sayfa numarası sıkıştırma) → test yeşil → LocalDB'de tekrar doğrulandı. Yolda ikinci bir hata çıktı: geniş `catch`, iç hatayı kullanıcıya doğrulama mesajı gibi gösteriyordu.

**Neden %100 kapsam hedeflenmez?**
Kapsam satırın çalıştığını gösterir, doğru çalıştığını göstermez. Bu haftanın dört hatası %98 kapsamlı kodda bulundu. Son yüzdeler boş sayfa modelleri ve çerçeve yapılandırması gibi değersiz yerlerdir. Sayıyı hedef yapmak assert'siz testler yazdırır. Bunun yerine riskli yerlere (sahiplik, sınırlar, para/sağlık değeri taşıyan hesaplar) yoğunlaşıldı ve testlerin gerçekten bir şey doğruladığı mutasyon kontrolüyle görüldü.

## Teorik kavramlar

- **Test piramidi:** çok sayıda hızlı birim testi, daha az entegrasyon, en az uçtan uca. Amaç geri bildirimin hızlı ve hatanın yerinin belli olması. Bu projede veritabanı kuralları ağırlıklı olduğu için orta katman en geniş; bellekte SQLite bu katmanı hızlı tutuyor.
- **Kod kapsamı:** satır kapsamı (çalışan satır oranı), dal kapsamı (`if`/`switch`/`??` dallarının her iki yönü). Dal kapsamı daha güçlüdür: bir satır çalışıp bir dalı hiç denenmemiş olabilir.
- **Mutasyon testi:** kod bilerek bozulur; testler kırılmıyorsa o kuralı aslında doğrulamıyordur. Elle, kritik kurallarda yapıldı (Stryker.NET gibi araçlar bunu otomatikleştirir).
- **Sınır değer analizi / denklik sınıfları:** girdiyi aynı davranan sınıflara böl (geçerli sayfa, sıfır/negatif, çok büyük); her sınıftan ve her sınırın iki yanından bir değer dene.
- **Test ikizleri:** sahte saat (`SabitSaat`), sahte HTTP işleyici, sahte bildirim kanalı, sahte model, `DispatchProxy` ile genel sahte.
