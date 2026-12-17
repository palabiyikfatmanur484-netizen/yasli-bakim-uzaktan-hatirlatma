# Yapay Zekâ Kullanım Günlüğü

Yapay zekâ (Claude) projede **danışman ve kod yardımcısı** olarak kullanıldı. Her öneri kabul edilmeden önce testle ve uygulama çalıştırılarak doğrulandı. Kodun her parçası ilgili haftanın dokümanında açıklanmıştır.

**Kurallar**

- Yapay zekânın önerdiği kod, test geçmeden ve anlaşılmadan projeye alınmaz.
- Gerçek kişisel veya sağlık verisi yapay zekâya verilmez; yalnızca sentetik örnek veri kullanılır.
- Mimari ve iş kuralı kararları (ne zaman alarm, kim silebilir vb.) gerekçesiyle dokümana yazılır.

## Haftalık kayıt

| Hafta | Konu | Yapay zekâ ne için kullanıldı | Nasıl doğrulandı | Ayrıntı |
|---|---|---|---|---|
| 3 | Mimari ve veri modeli | Bu hafta için ayrı kayıt tutulmadı | — | [Mimari](Mimari.md), [ER](ER-Diyagrami.md) |
| 4 | Veritabanı | İndeks önerileri (hangi sorgu hangi bileşik indeksi kullanır), CHECK kısıtı ifadeleri, SQL Server'daki çoklu cascade yolu sorunu, migration komutları | `dotnet test`, `02_ornek_sorgular.sql` LocalDB'de çalıştırıldı | [Veritabani.md](Veritabani.md#yapay-zekâ-kullanımı) |
| 5 | Kimlik doğrulama | OWASP parola saklama önerileri (PBKDF2 iterasyon sayısı), çerez güvenlik ayarları, IDOR ve kullanıcı tespiti (user enumeration) açıkları ve testleri | 28 kimlik/yetki testi, LocalDB'de elle deneme | [Guvenlik.md](Guvenlik.md#yapay-zekâ-kullanımı) |
| 6 | Hatırlatma | Tekrar modelleme (kural mı, satır mı), ay sonu kenar durumu, onay penceresi kuralları, overposting ve sahiplik örnekleri, `TimeProvider` ile test edilebilir saat | 34 yeni test, LocalDB'de çalıştırma | [Hatirlatma.md](Hatirlatma.md#yapay-zekâ-kullanımı) |
| 7 | Günlük durum ve aktivite | Tek tablo / ayrı tablo karşılaştırması, CHECK örnekleri, geriye dönük giriş ve silme kurallarının gerekçesi, erişilebilirlik önerileri, sayfa testlerindeki HTML kodlama sorunu | 41 yeni test, LocalDB'de çalıştırma | [GunlukDurum.md](GunlukDurum.md#yapay-zekâ-kullanımı) |
| 8 | Entegrasyon ve ara sürüm | Aşağıda | 126 test + LocalDB'de demo akışı | [AraSurum.md](AraSurum.md) |
| 9 | Harici API (konum, bildirim) | Aşağıda | 161 test (sahte HTTP işleyiciyle), LocalDB + gerçek Nominatim ile canlı deneme | [Entegrasyon.md](Entegrasyon.md) |

## Hafta 8 ayrıntısı

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | "Uygulama açılmıyor" (`ERR_CONNECTION_REFUSED`) | Uygulamanın çalışmadığını, `/Panelim`'in yalnızca Yaşlı rolüne açık olduğunu tespit etti | Demo hesaplarıyla giriş akışını öğrendim | Tarayıcıda giriş + `/Panelim` 200 |
| 2 | Entegrasyon hatalarını ayıklama | Modüller arası çağrıları taradı: `GorulduIsaretleAsync` hiçbir yerden çağrılmıyor, `OlayManager` sahiplik kontrolü yapmıyor ve `DateTime.Now` kullanıyor | Olayı yalnızca **atanmış bakıcı** kapatsın, yönetici yalnızca görsün (Hafta 7 ilkesiyle tutarlı) | `OlayTestleri` (7), `UctanUcaTestleri` (3) |
| 3 | Refaktör: `OlayManager` | `TimeProvider` + `IGenericRepository<YasliBakici>` enjeksiyonu, `YetkiliOlayGetirAsync` yardımcı metodu | İmza değişikliği (`CozulduIsaretleAsync(olayId, bakiciId)`) eski testi kırdı, test güncellendi | Regresyon: tüm testler |
| 4 | Acil butona çift basma | 5 dakikalık tekrar penceresi önerisi | Çözülmüş olay sayılmasın (yeni acil durum = yeni alarm) | 2 birim testi + uçtan uca adım 5 |
| 5 | Sürümleme | SemVer açıklaması, `Directory.Build.props`, sayfa altında sürüm | `0.1.0` seçildi (0.x = ilk geliştirme) | `SurumSayfaAltindaGorunur` testi |
| 6 | Uçtan uca test | Demo senaryosunu HTTP testine çevirme (`WebApplicationFactory`) | Senaryo adımları demo tablosuyla birebir aynı tutuldu | Test geçiyor; LocalDB'de `curl` ile aynı akış |
| 7 | Doküman | Demo senaryosu, sözlü sınav cevap taslakları, ilerleme raporu | Cevapları kendi cümlelerimle sözlüde anlatacağım | — |

**Yapay zekânın yaptığı ve düzeltilen hata:** yazdığı bir test, yanlış soyadı ("Ayşe Yılmaz") kontrol ettiği için her durumda geçiyordu. Yani hiçbir şeyi doğrulamıyordu. Ayşe'nin gerçek soyadı (Örnekoğlu) ile düzeltildi ve kontrolün anlamlı olduğunu göstermek için atanmış bakıcının bu adı **gördüğü** de eklendi. Ders: geçen bir test her zaman doğru test değildir; testin kırılabildiğini de görmek gerekir.

**Açıklama:** AI'nın önerdiği kodun satır satır açıklaması [AraSurum.md → Soru 4](AraSurum.md#sözlü-sınav-soruları)'te.

## Hafta 9 ayrıntısı

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | Hangi bildirim servisi? | SMS (ücretli, hesap doğrulaması), e-posta (SMTP, yavaş), ntfy (ücretsiz, anahtarsız deneme, Bearer token desteği) karşılaştırması | ntfy seçildi; kanal arayüzle (`IBildirimKanali`) soyutlandı | — |
| 2 | API dokümantasyonu çözümleme | ntfy JSON yayınlama biçimi, hata gövdesi (`code`, `http`, `error`), `Retry-After`; Nominatim `reverse` parametreleri ve kullanım politikası (User-Agent, 1 istek/sn) | Türkçe başlık HTTP başlığında bozulacağı için JSON gövde | `EntegrasyonTestleri` (13) |
| 3 | Hata yönetimi | Geçici/kalıcı hata sınıflandırması, katlanarak artan bekleme, giden kutusu (outbox) önerisi | En fazla 3 deneme; acil istek harici servisi beklemez | `BildirimTestleri` (17) |
| 4 | Gizli anahtar | `user-secrets` ve ortam değişkeni (`__` ayracı) | Anahtar `appsettings.json`'a hiç yazılmadı | `git grep Token` yalnızca kod/doküman |
| 5 | Konum | Geolocation API zaman aşımı, izin reddi, `0,0` hatası | Alarm konumu asla beklemez; konum yoksa kayıtlı adres | 3 sayfa + 5 servis testi |
| 6 | Kültür hatası | Türkçe sistemde form sayılarının virgülle okunacağı uyarısı | Konum metin alınıp `InvariantCulture` ile çevriliyor | `AcilButon_KonumlaKaydedilir...`, `HaritaAdresi_TurkceKulturdeDeNoktaKullanir` |

**API çağrılarını kendim test ettim:** testler sahte HTTP işleyiciyle (internete çıkmadan) her yanıt türünü deniyor. Ayrıca uygulama LocalDB'de çalıştırıldı ve gerçek Nominatim çağrısı yapıldı (Kızılay koordinatı → "Gazi Mustafa Kemal Bulvarı, Kızılay Mahallesi, Çankaya, Ankara…").

**Canlı denemede bulunan hata:** adres yalnızca bildirim gönderilmeden hemen önce soruluyordu. Hiçbir yakının konusu tanımlı değilken panelde adres de çıkmıyordu. Adres sorgusu konu kontrolünden önceye alındı ve bunun için test eklendi (`HicbirYakinaGonderilmese_DeAdresBulunur`).
