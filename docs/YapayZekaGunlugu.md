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
| 10 | Yapay zekâ bileşeni (aktivite anomali) + kural tabanlı anomali | Aşağıda | 242 test (81 yeni; sahte model + sahte HTTP), 2 mutasyon kontrolü | [YapayZekaBileseni.md](YapayZekaBileseni.md), [Anomali.md](Anomali.md) |
| 11 | Yakın paneli ve acil durum modülü | Aşağıda | 279 test (37 yeni), 2 mutasyon kontrolü | [YakinPaneli.md](YakinPaneli.md) |
| 12 | Bakım raporu ve bildirimler | Aşağıda | 322 test (43 yeni), 2 mutasyon kontrolü, LocalDB'de çalıştırma ve grafiklerin ekran görüntüsüyle kontrolü | [BakimRaporu.md](BakimRaporu.md) |
| 13 | Test ve hata ayıklama | Aşağıda | 346 test (24 yeni), kapsam ölçümü, LocalDB'de hatanın yeniden üretilmesi ve düzeltmenin doğrulanması | [TestRaporu.md](TestRaporu.md), [HataAyiklamaRaporu.md](HataAyiklamaRaporu.md) |
| 14 | Dokümantasyon, arayüz, dağıtım | Aşağıda | 353 test (7 yeni), yayın çıktısı Production + LocalDB ile çalıştırıldı, 1 mutasyon kontrolü, ekran görüntüsü | [Kurulum.md](Kurulum.md), [Erisilebilirlik.md](Erisilebilirlik.md) |
| 15 | Final entegrasyon ve savunma | Aşağıda | 388 test (35 yeni), yetki matrisi LocalDB'de, 1 mutasyon kontrolü, CI | [Savunma.md](Savunma.md) |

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

## Hafta 10 ayrıntısı

Bu haftanın iki tarafı var: (a) geliştirmede yapay zekâ yardımı (önceki haftalar gibi), (b) **ürünün içindeki** yapay zekâ bileşeni: istemi, çıktıları ve doğrulaması. Aşağıda ikisi de kayıtlı.

### a) Geliştirmede yardım

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | Kural tabanlı anomali (önce "Hafta 9" diye başlanmıştı) | Sessizlik (12 sa, yalnızca gündüz, "Kaçırıldı" yaşam belirtisi sayılmaz), art arda 3. alınmayan doz → Kritik, filtre, toplu kapatma | Ders planında Hafta 9 harici API olduğu için bu iş Hafta 10'a taşındı, etiketler düzeltildi | 26 test; eşik 3→4 ve "dönem başına tek olay" bozulunca 4 test kırıldı |
| 2 | Yapay zekâ ne yapsın? | Tek kayıt yerine **haftalık örüntü** karşılaştırması; kural katmanının yedek ve alt sınır olarak kalması | Model kararı kuraldan en çok ±1 düzey farklı olabilir, Yüksek kural düşürülemez | `SonDuzey` testi (6 durum) |
| 3 | Hangi model ve nasıl çağrılır? | Resmî `Anthropic` C# SDK'sı, `claude-opus-5-5`, yapılandırılmış JSON çıktı, `effort: low`, sunucu taraflı yedek model, tipli hata sınıfları | Çağrı başarısızlığında istisna yerine hata nesnesi; zaman aşımı 60 sn | `ClaudeAnalizcisiTestleri` (4, sahte HTTP) |
| 4 | Çıktı doğrulama | Biçim/sözlük/tutarlılık denetimleri | **Dayanak** (verisi olmayan ölçüye gerekçe) ve **güvenlik** (ilaç/doz önerisi) denetimlerini ekledim; "kesinlikle" kelimesini yanlışlıkla yakalamaması için ifade daraltıldı | 19 geçersiz yanıt türü + geçerli yanıt testleri |
| 5 | Gizlilik | Yalnızca sayısal özet gönderme | Kimlik numarası bile istemde yok; test adı/telefon/adres/hastalık/not geçmediğini denetliyor | `Istem_KisiselVeriIcermez...`, uçtan uca testte "Hasan" ve "Alzheimer" yok |
| 6 | Test verisinde sınır hatası | — | İlk denemede "7 gün önce 09:00" kaydı önceki döneme düştü (dönem sınırı şimdi−7 gün 12:00). Test verisi şimdiye göre kaydırıldı; üretim kodu doğruydu | `OzetCikar_IkiDonemiAyirir...` |

**Testlerin anlamlı olduğunu gösterme (mutasyon):** (1) "kural Yüksek ise model düşüremez" koşulu kaldırıldı → 2 test kırıldı; (2) dayanak denetimi kapatıldı → 1 test kırıldı. İkisi de geri alındı, 242 test geçiyor.

### b) Ürünün içindeki yapay zekâ: istem ve çıktı

**Sistem istemi** (`AktiviteAnalizKurallari.SistemIstemi`, olduğu gibi):

```text
Bir uzaktan bakım uygulamasında, evinde yalnız yaşayan bir yaşlının kayıt özetini inceliyorsun.
Görevin: son 7 günü önceki 7 günle karşılaştırıp yakınlarının dikkat etmesi gereken bir değişiklik olup olmadığına karar vermek.
Bu bir erken uyarıdır; tıbbi değerlendirme değildir. Kararın bir bakıcı panelinde gerekçeleriyle gösterilecek.

Veri:
- "son_7_gun" ve "onceki_7_gun" aynı ölçüleri içerir.
- ort_ruh_hali 1 (çok iyi) ile 5 (çok kötü) arasındadır: değerin artması kötüleşmedir. ort_agri 0–10 arasıdır.
- null, o dönemde o ölçü için kayıt olmadığı anlamına gelir. null'ı sıfır ya da kötüleşme olarak yorumlama.
- kayitli_gun, yaşlının kendisinin ya da bakıcısının kayıt bıraktığı gün sayısıdır (0–7).
- "kural_sinyalleri" sabit eşiklerle bulunmuş değişikliklerdir. Dikkate al ama yalnızca tekrarlama: birlikte ne anlattıklarını değerlendir.

Düzeyler:
- yok: belirgin değişiklik yok.
- dusuk: tek bir ölçüde hafif değişiklik; izlemek yeterli.
- orta: tek ölçüde belirgin ya da birkaç ölçüde birlikte kötüleşme; yakının yaşlıyı araması uygun.
- yuksek: birden çok ölçüde belirgin ve birlikte kötüleşme; aynı gün ilgilenilmeli.
Küçük sayılardan doğan büyük yüzde farkları (ör. 2 dozdan 1'i) ya da tek ölçüdeki hafif dalgalanma tek başına orta veya yuksek gerekçesi değildir.

Yanıt:
- Her gerekçe verideki bir ölçüye dayanmalı ve iki dönemin değerlerini anmalı.
  "alan" şunlardan biridir: ilac_uyumu, agri, ruh_hali, aktivite, durum_bildirimi, veri_eksikligi.
- anomali_var false ise duzey "yok" olur ve gerekceler boş kalır. anomali_var true ise en az bir gerekçe yaz.
- oneri yakına yönelik tek cümlelik somut bir adımdır (ör. "Bugün arayıp ağrısının nasıl olduğunu sorun.").
  Teşhis koyma; ilaç başlatma, bırakma ya da doz değiştirme önerme.
- Türkçe yaz; en fazla 5 gerekçe, her biri 300 karakterden kısa.
```

**Kullanıcı mesajı örneği** (testteki "kötüleşen iki hafta" verisinden üretilen gerçek istem; ad, kimlik, telefon, not yok):

```text
Kayıt özeti:
{"son_7_gun":{"kayitli_gun":7,"planlanan_doz":14,"alinan_doz":7,"atlanan_doz":0,"kacirilan_doz":7,"ilac_uyumu_yuzde":50,"durum_bildirimi":7,"ort_ruh_hali":4,"ort_agri":6,"en_yuksek_agri":6,"aktivite_dakika":70,"aktivite_sayisi":7},
 "onceki_7_gun":{"kayitli_gun":7,"planlanan_doz":14,"alinan_doz":14,"atlanan_doz":0,"kacirilan_doz":0,"ilac_uyumu_yuzde":100,"durum_bildirimi":7,"ort_ruh_hali":2,"ort_agri":2,"en_yuksek_agri":2,"aktivite_dakika":280,"aktivite_sayisi":7}}

Kural sinyalleri (kural düzeyi: yuksek):
[{"alan":"ilac_uyumu","duzey":"yuksek","aciklama":"İlaç uyumu %100 → %50 (50 puan düşüş)."}, {"alan":"agri", ...}, {"alan":"ruh_hali", ...}, {"alan":"aktivite", ...}]
```

**Beklenen çıktı biçimi** (JSON şeması API'ye verilir; aşağıdaki örnek testte sahte modelin döndüğü yanıttır, gerçek model çıktısı değildir):

```json
{"anomali_var":true,"duzey":"yuksek",
 "gerekceler":[{"alan":"agri","aciklama":"Ağrı ortalaması 1'den 8'e çıktı."},
               {"alan":"aktivite","aciklama":"Yürüyüş haftalık 420 dakikadan 35 dakikaya düştü."}],
 "oneri":"Bugün arayıp ağrısını sorun; gerekirse doktora götürün."}
```

**Reddedilen çıktı örnekleri ve sistemin davranışı** (hepsi testte var):

| Model yanıtı | Neden reddedildi | Sistem ne yaptı |
|---|---|---|
| `Her şey yolunda.` | JSON değil | Kural sonucu (Yüksek), kaynak "Kural (yapay zekâ yanıtı kullanılamadı)", ham yanıt saklandı |
| `{"anomali_var":false,"duzey":"orta",...}` | Tutarsız | Aynı |
| `{"duzey":"kritik",...}` | Sözlük dışı düzey | Aynı |
| Ağrı verisi yokken `{"alan":"agri","aciklama":"Ağrı arttı."}` | Dayanaksız gerekçe (uydurma) | Aynı |
| `"oneri":"Ağrı kesici dozunu artırın."` | İlaç/doz önerisi | Aynı |
| `stop_reason: refusal` | Model reddetti (yedek model de) | Aynı, neden "Model yanıt vermeyi reddetti." |
| 401 / zaman aşımı / ağ hatası | Çağrı başarısız | Aynı, neden kayıtlı; uygulama çökmez |

**Canlı API denemesi:** projede API anahtarı tanımlı olmadığı için gerçek modelle çalıştırılmadı. Anahtar tanımlanınca ilk gerçek yanıtlar `AktiviteAnalizleri.YapayZekaYaniti` sütunundan bu tabloya eklenecek.

## Hafta 11 ayrıntısı

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | Acil durum akışı nasıl olmalı, görülmeyen acilde ne yapılır? | "Yükseltme (escalation)" kavramı; süre + tekrar sayısı seçenekleri | **5 dakika, yalnızca bir kez**, aynı yakın listesine. Sonsuz tekrar 10 sn'de bir bildirim yağdırırdı; ikinci kademe (112 / yönetici) bilinen sınır olarak bırakıldı | Sınır testi: 4:59'da yok, 5:00'te var; görülmüş, çözülmüş, zaten yükseltilmiş ve acil olmayan olayda yok |
| 2 | Diğer modüllerin olayları yakına nasıl bildirilsin? | İki seçenek: her olay üreten yere bildirim kodu eklemek ya da olaya "planlanmadı" işareti koyup tek yerde planlamak | İkincisi (giden kutusu genişletmesi). Olay üreten beş yer değişmedi; yeni olay türü kendiliğinden bildirilir | Planlama testleri; uçtan uca Hafta 11 adımı |
| 3 | Migration'da eski olaylar ne olacak? | Yeni `bool` sütunu varsayılanla `false` olur → ilk açılışta geçmiş tüm olaylar için bildirim gider uyarısı | Migration'da mevcut satırlar için varsayılan **`true`** elle yazıldı; örnek veri de olaylarını "planlandı" işaretler | LocalDB'de migration uygulandı: mevcut olaylardan planlanmamış kalan 0, 5 bakıcının tercihi "Yüksek" (SQL sorgusuyla bakıldı) |
| 4 | Bildirim tercihi doğrulaması | Üç katmanlı doğrulama önerisi | Sayfa (model bağlama), servis (`ArgumentException`), veritabanı (CHECK 1–4). Acil buton tercihten bağımsız: "bildirim kapatma, acili kaçırma isteği değildir" | Geçersiz değer üç katmanda ayrı ayrı test edildi |
| 5 | Kart durumu kuralı | Sinyallerin önceliklendirilmesi (acil > yüksek olay / 12 sa sessizlik / Orta+ analiz > açık olay / kayıt yok) | Kural saf fonksiyon (`YakinPaneliKurallari.GenelDurum`); sessizlik eşiği Hafta 10'daki sabitten okunur, iki yerde ayrı sayı tutulmaz | 8 durumlu Theory testi |
| 6 | Erişilebilirlik | Durumun yalnızca renkle verilmemesi; rozete ekran okuyucu metni; otomatik yenilemenin kullanıcıyı bölmemesi | Renk + simge + metin; `aria-label`; yenileme olay seçiliyken / yazarken / sekme gizliyken yapılmaz ve kapatılabilir | Sayfa testleri (kart `aria-label`, rozet metni) |

**Mutasyon kontrolü** (testlerin gerçekten hatayı yakaladığını görmek için kod bilerek bozuldu, sonra geri alındı):

| Bozulan kural | Sonuç |
|---|---|
| "Acil buton tercihten bağımsız her zaman bildirilir" kaldırıldı | 1 test kırıldı |
| Yükseltme sorgusundan `Durum == Acik` koşulu kaldırıldı (görülmüş olay da yükseltilir) | 1 test kırıldı |

**Yapay zekânın önerdiği ama kullanmadığım:** gerçek zamanlı güncelleme için SignalR. Bu haftanın kapsamı için 60 sn'lik sayfa yenilemesi yeterli ve test edilmesi kolay; bilinen sınır olarak kaydedildi.

## Hafta 12 ayrıntısı

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | Hangi göstergeler, nasıl hesaplanmalı? | Gösterge listesi; tepki süresinde ortalama yerine ortanca önerisi (çarpık dağılım) | Beş boyut + önceki dönemle karşılaştırma. Tepki süresi için olaya `GorulmeZamani` eklendi (önceden ölçülemiyordu) | Formül testleri (ör. 4 dozdan 1 zamanında + 1 geç = %50; [5,1,3] → 3; [10,1,3,2] → 2,5) |
| 2 | Eksik veri | "Kayıt olmayan gün 0 değil bilinmiyor" ilkesi; günlük aktivitenin kayıtlı güne bölünmesi; sansürlü veri (görülmemiş olay) uyarısı | Eksik gün `null`: ortalamaya girmez, grafikte boşluk, CSV'de boş hücre, raporda açık uyarı | Test + mutasyon (aşağıda) |
| 3 | Grafik kütüphanesi mi, sunucu tarafı SVG mi? | Karşılaştırma; grafik tasarım kuralları (tek eksen, tek seri tek renk, ince işaretler, eksik veri boşluğu, tablo karşılığı) | Sunucu tarafı SVG: bağımlılık yok, yazdırınca görünür, birim testle doğrulanır. Ağrı / ruh hali / uyum ayrı grafik (çift eksen yok) | SVG testleri; sayfanın Edge ile ekran görüntüsü alındı |
| 4 | Ekran görüntüsü kontrolü | Görüntüdeki sorunları tespit: ruh hali eksen etiketi ("Çok kötü") soldan kesiliyordu; yazılar ölçeklenince ~8 px kalıyordu; ortalama etiketi sütunların üstünde okunmuyordu | Sol boşluk en uzun etikete göre hesaplanıyor; görünüm genişliği 640 → 560, yazı 11 → 12 px; etikete beyaz hale | Yeniden ekran görüntüsü |
| 5 | CSV dışa aktarma | Türkçe Excel için `;` + BOM; **CSV/formül enjeksiyonu** uyarısı | Hücre `= + - @` ile başlıyorsa başına `'` | `=HYPERLINK(...)`, `=cmd\|...` örnekleri testte metin olarak çıkıyor |
| 6 | Bildirim geçmişinin saklanması | Saklama süresi ve zamanlanmış temizlik önerisi | 180 gün, yalnızca işlemi bitmiş kayıtlar, tek SQL `DELETE`; olay silinmez | Sınır testi (181. gün silinir, 180. gün ve bekleyen kalır) |
| 7 | Kod incelemesi | Bildirim kayıtlarının oluşma zamanı `DateTime.Now` ile yazılıyordu (uygulamanın geri kalanı `TimeProvider`) | Düzeltildi (`OlusturmaTarihi = simdi`) | Test: oluşturma zamanı sabit test saatine eşit |

**Mutasyon kontrolü:**

| Bozulan kural | Sonuç |
|---|---|
| Kayıt olmayan günün aktivitesi "bilinmiyor" yerine 0 sayıldı | 2 test kırıldı (günlük seri, CSV) |
| CSV formül enjeksiyonu koruması kaldırıldı | 5 test kırıldı |

**Testte yakalanan kendi hatalarım:** test verisinde aktivite kaydına kategori yazmamışım ve 500 dakika girmişim (veritabanı kısıtları reddetti: kategori zorunlu, süre en çok 480); bir testte beklenen tepki süresini 5 gün yazmışım, doğrusu 4 gün 4 saatti. Üçü de testte düzeltildi; üretim kodu doğruydu.

**LocalDB'de deneme:** migration uygulandı; `elif@ornek.test` ile 7/30/90 günlük rapor, bildirim geçmişi ve iki CSV 200 döndü, uygulama günlüğünde hata yok. Geliştirme veritabanındaki Ayşe'nin son 30 günde kendi girdiği kayıt olmadığı için rapor "hiç kayıt gelmedi" uyarısıyla uyum %0 gösterdi; bu doğru davranış. Dolu grafiklerin görünümü sentetik veriyle ayrıca kontrol edildi ([görsel](gorseller/rapor-grafikleri-ornek.png)).

## Hafta 13 ayrıntısı

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | Kapsam ölçümü | `coverlet` ayarı; migration'ların ölçümü bozduğu tespiti (veri erişimi %8 görünüyordu) | Migration ve üretilmiş kod hariç tutuldu; kapsam hedef değil "nereye bakılır" haritası olarak kullanıldı | Hariç tutunca veri erişimi %99,7 |
| 2 | Uç değer listesi | Kullanıcının kontrol ettiği her sayı/tarih için iki uç önerisi; `(sayfa − 1) × 50` taşması şüphesi | 17 sayfa düzeyi uç değer testi | 3 gerçek hata (#15, #16, #18) |
| 3 | Hata ayıklama | Testin neden geçtiği hipotezi (SQLite negatif OFFSET'i yutuyor), LocalDB'de doğrulama önerisi | Önce depoya SQL Server kuralı eklenip test kırmızıya döndürüldü, sonra düzeltildi | LocalDB günlüğünde `OFFSET may not be negative` → düzeltmeden sonra 200 |
| 4 | Geniş `catch` | Programlama hatasının doğrulama mesajı gibi gizlendiğinin fark edilmesi | Yalnızca düz `ArgumentException` yakalanıyor; diğer 4 yer "kalan risk" olarak yazıldı | Test: büyük sayfa numarası gerçekten bildirim listesini gösteriyor |
| 5 | Arka plan servisleri | `DispatchProxy` ile beş servis için tek genel sahte | Tur hatasında çökmeme ve günlüğe yazma test edildi | 5 servis × (başarılı, hatalı) |
| 6 | Belgeler | Test raporu, hata listesi, hata ayıklama raporu taslakları | Listedeki her test adı ve sınır değeri koddan kontrol edildi; yanlış yazılanlar düzeltildi (uçtan uca listesinde olmayan "Hafta 9" testi, "9/10. denemede kilit" → 5 deneme, sınır değerleri) | `grep` ile test adları |

**Yapay zekânın belge taslağındaki hatalar:** hata listesinde bir testin nasıl yanlış geçtiğini açıklarken gerçekte bilinmeyen bir mekanizma ("`DoesNotContain` hep doğruydu") uydurulmuştu; günlükteki asıl kayda göre düzeltildi. Hata ayıklama raporunda bir komut satırı düzenlemesi Türkçe karakterleri bozdu (UTF-8 iki kez kodlandı); düzeltildi ve dosyada bozuk karakter kalmadığı kontrol edildi.

## Hafta 14 ayrıntısı

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | Tek hata tipi | 44 `throw` ve 35 test iddiasının toplu dönüşümü | `IsKuraliHatasi` `Exception`'dan türedi (`ArgumentException`'dan değil): yoksa aynı sorun geri gelirdi | Daraltma 2 gizli hatayı ortaya çıkardı (#19, #20); düzeltildi, servis testi eklendi |
| 2 | Dağıtım sorunları listesi | Konteynerde UTC saat, kalıcı olmayan anahtar, HTTPS/vekil, sunucu dili | Kültür sorununu gerçek bir hata olarak ele alıp düzelttim | Testin önce **yanlışlıkla geçtiği** görüldü (test sunucusu kültürü taşımıyor); test varsayılan kültürü değiştirecek biçimde yeniden yazıldı ve düzeltme kaldırılınca kırıldığı görüldü |
| 3 | Canlı ayarları | `appsettings.Production.json`, sağlık kontrolü, anahtar klasörü | Bağlantı dizesi canlıda bilerek boş: unutulursa yerel veritabanına sessizce bağlanmasın | Yayın çıktısı Production'da: ayarsız başlatma durdu; `/saglik` 200; HTTPS giriş; yeniden başlatmada oturum korundu |
| 4 | Dockerfile / compose | Çok aşamalı imaj, root olmayan kullanıcı | Bu makinede Docker yok; dosyalar "denenmedi" olarak işaretlendi | — (dürüstçe belgelendi) |
| 5 | Erişilebilirlik | WCAG kriterleriyle eşleştirme | Yaşlı kullanıcı için en önemlisi mobil yazı boyutu | Ekran görüntüsü; ilk görüntüdeki "taşma"nın tarayıcının 496px en küçük penceresinden kaynaklandığı ölçülerek anlaşıldı |
| 6 | Belgeler | Kurulum, teknik doküman, erişilebilirlik taslakları | İddialar koddan kontrol edildi | Aşağıdaki yanlışlar düzeltildi |

**Yapay zekânın taslaklarındaki hatalar:**
- Gizlilik sayfasına "ntfy'ye tanı veya ilaç adı gönderilmez" yazılmıştı. Kod okununca bildirimde yaşlının adının, olay açıklamasının (kaçırılan hatırlatmanın başlığı, yani ilaç adı olabilir), acil durumda telefonun ve konumun gittiği görüldü. Sayfa gerçeğe göre yazıldı ve bu bir risk olarak kurulum kontrol listesine eklendi.
- Erişilebilirlik belgesinde grafik mavisi için "4,5:1'in üzerinde" denmişti. Hesaplanınca 4,13:1 çıktı: grafik öğesi için yeterli (3:1), metin için değil. Belge düzeltildi.
- Teknik dokümantasyon taslağında üç ayrıntı koddan farklıydı. ntfy yeniden deneme sayısı "en fazla 5" yazılmıştı; koddaki değer 3 (`BildirimKurallari.EnFazlaDeneme`). Acil buton metodu `AcilBildirAsync` diye uydurulmuştu; gerçek adı `AcilButonAsync`. Sıralama diyagramında adres olay açılırken çözülüyor gösterilmişti; gerçekte bildirim gönderilirken arka planda `BildirimManager` çözüyor. Üçü de düzeltildi.

## Hafta 15 ayrıntısı

| # | İstek / kullanım | Yapay zekânın katkısı | Benim kararım / değişikliğim | Doğrulama |
|---|---|---|---|---|
| 1 | Final entegrasyon testi | Rol × sayfa yetki matrisi fikri, final senaryosunun adımları | Beklenen değerler sayfa öz niteliklerinden çıkarıldı, sonuca uydurulmadı | 35 test ilk denemede geçti. Bu yüzden testin işe yaradığını görmek için Rapor sayfasından rol kısıtı kaldırıldı: test kırıldı |
| 2 | Mutasyonun ortaya çıkardığı risk | — | Rol kısıtı kalkınca yaşlının **başka yaşlının raporunu** görebildiği görüldü (servis "bakıcı kimliği yok"u yönetici sayıyor). Final sürümde servis değiştirilmedi; risk CHANGELOG, Savunma ve "yeniden yapsam"a yazıldı | Kısıt yerindeyken matris testi ve LocalDB denemesi "engellendi" gösteriyor |
| 3 | Gerçek uygulamada doğrulama | curl ile 3 rol × 19 adres betiği | — | LocalDB sonucu testteki matrisle 19/19 aynı; günlükte hata yok |
| 4 | CI | GitHub Actions iş akışı | Windows çalıştırıcı (geliştirme ortamıyla aynı); gizli değer yok | Aynı komutlar (Release derleme, test, `publish --no-build`) yerelde çalıştırıldı |
| 5 | Savunma belgesi | Demo betiği, sunum akışı, soru cevapları taslağı | Sayılar komutla sayıldı (commit, satır, migration) | Düğme adları koddan düzeltildi ("Aldım" değil "✓ Yaptım", "ACİL YARDIM"); "gerçek ntfy elle denendi" iddiası yanlıştı (yalnızca Nominatim denenmişti), düzeltildi |
