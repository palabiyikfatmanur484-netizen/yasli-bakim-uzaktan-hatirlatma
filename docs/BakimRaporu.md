# Raporlama ve Bildirimler: Bakım Raporu (Hafta 12)

Sürüm: `0.5.0`. Önceki modüller veriyi **topluyor** (hatırlatma onayları, günlük durum, aktiviteler, olaylar, bildirimler). Bu modül veriyi **özetler**: yakın, son 7/30/90 günde yaşlının nasıl olduğunu tek sayfada görür, önceki dönemle karşılaştırır, dışa aktarır. Bildirimlerin geçmişi de ayrı bir sayfada izlenir.

## Ne eklendi?

1. **Dönemsel bakım raporu** (`/Rapor`): yaşlı + dönem (7 / 30 / 90 gün) seçilir. Altı gösterge kutusu (önceki döneme göre değişimle), dört günlük grafik, iki dağılım grafiği, günlük değer tablosu, "verinin sınırları" uyarıları.
2. **Aktivite grafikleri**: sunucuda üretilen SVG (JavaScript ve dış kütüphane yok). İlaç uyumu, ağrı, ruh hali (çizgi), günlük aktivite dakikası (sütun), olay türleri ve aktivite türleri (yatay çubuk).
3. **Bildirim geçmişi** (`/Bildirimler`): yaşlı, durum ve tarihe göre süzgeç, sayfalama (50'şer), CSV.
4. **Dışa aktarma**: rapor ve bildirim geçmişi için CSV (Türkçe Excel uyumlu), rapor için "Yazdır / PDF" (yazdırma stil sayfası).
5. **Zamanlama**: `BildirimTemizlikServisi` her gün saklama süresi (180 gün) dolmuş bildirimleri siler.
6. **Tepki süresi** için olaya `GorulmeZamani` (ilk "Gördüm" ya da doğrudan "Çözüldü" anı) eklendi.

![Grafiklerin örnek veriyle görünümü](gorseller/rapor-grafikleri-ornek.png)

*Görsel sentetik örnek veriyle üretildi (gerçek kişi verisi değildir); boşluklar "o gün kayıt yok" günleridir.*

## Dosyalar

| Katman | Dosya | Görev |
|---|---|---|
| Entities | `Olay.GorulmeZamani` | İlk tepki anı (tepki süresi ölçütü) |
| DataAccess | `IOlayRepository.GetDonemOlaylariAsync`, `IBildirimRepository.GetGecmisAsync` / `EskileriSilAsync`, `BildirimSorgusu`; migration `BakimRaporu` | Dönem sorguları, sayfalı geçmiş, tek SQL `DELETE`; `CK_Olay_GorulmeZamani`, `IX_Bildirim_Olusturma` |
| Business | `Kurallar/BakimRaporuKurallari.cs` | Tüm toplama hesapları (saf fonksiyon) |
| Business | `Raporlama/BakimRaporu.cs` | Rapor kayıtları (`DonemOlcutleri`, `GunlukDeger`, `OlayOlcutleri`, …) |
| Business | `Raporlama/CsvYazici.cs` | CSV (ayraç `;`, UTF-8 BOM, formül enjeksiyonu koruması) |
| Business | `IRaporService` / `RaporManager` | Sahiplik, dönem doğrulama, veri okuma, sayfalama |
| Business | `BildirimManager.EskiBildirimleriTemizleAsync`, `BildirimKurallari.SaklamaSuresi` | Saklama süresi |
| Sunum | `Grafikler/SvgGrafik.cs` | Çizgi, sütun, yatay çubuk SVG'leri |
| Sunum | `Pages/Rapor`, `Pages/Bildirimler`, `Servisler/BildirimTemizlikServisi.cs`, `site.css` (grafik + yazdırma) | Arayüz, zamanlayıcı |
| Test | `BakimRaporuTestleri.cs` (28 test yöntemi, 42 durum), `UctanUcaTestleri` Hafta 12 adımı | Hesaplar, CSV, SVG, veritabanı, sayfalar, uçtan uca |

## Göstergeler ve hesaplama kuralları

Rapor **her açılışta ham kayıtlardan hesaplanır**; ayrı bir rapor tablosu yoktur. Böylece sonradan girilen bir kayıt (ör. geriye dönük aktivite) rapora hemen yansır ve iki yerde tutarsız veri oluşmaz. Dönem "bugün dahil son N gün"dür: `[bugün − (N−1), yarın 00:00)`. Karşılaştırma, hemen önceki aynı uzunluktaki dönemle yapılır.

| Gösterge | Formül | Hangi veriden | Eksik veri |
|---|---|---|---|
| İlaç uyumu | (zamanında + geç alınan) / planlanan ilaç dozu | Hatırlatma onayları (`PlanlananZaman` ile döneme atanır, `Hatirlatma.Tur = İlaç`) | Planlanan doz yoksa "—" (0 değil) |
| Hatırlatma uyumu | aynı, tüm hatırlatma türleri | Aynı | Aynı |
| Ortalama ağrı / en yüksek | Günlük durumların ortalaması; aynı gün birden fazla girildiyse **sonuncusu** | Günlük durum | Yalnızca girilen günler; hiç yoksa "—" |
| Ortalama ruh hali | Aynı (1 çok iyi – 5 çok kötü) | Günlük durum | Aynı |
| Günlük aktivite | toplam aktivite dakikası / **kayıtlı gün** | Aktivite kayıtları | Hiç kayıtlı gün yoksa "—" |
| Kayıtlı gün | Yaşamsal belirti olan gün sayısı (sistemin yazdığı "kaçırıldı" kaydı sayılmaz) | Tüm kayıtlar | — |
| Olaylar | Sayı; türe, seviyeye göre; acil; çözülmemiş; tekrar bildirilen | Olaylar (`OlusmaZamani`) | — |
| Ortanca tepki süresi | ortanca(GorulmeZamani − OlusmaZamani) | Olaylar | Görülme zamanı olmayan olaylar hariç, sayısı yazılır |
| Ortanca çözülme süresi | ortanca(CozulmeZamani − OlusmaZamani) | Çözülmüş olaylar | — |

**Neden ortalama değil ortanca?** Tepki süreleri çarpıktır: 10 olaydan 9'u 5 dakikada, biri gece 9 saatte görülürse ortalama ~58 dk, ortanca 5 dk çıkar. Ortanca "genelde ne kadar sürede bakılıyor"u, uç değer ise tabloda ayrıca görülür.

**Neden günlük aktivite kayıtlı güne bölünüyor?** 30 günün 10'unda hiç kayıt yoksa bu günlerde yaşlının hareketsiz olduğunu bilmiyoruz, yalnızca kayıt olmadığını biliyoruz. 30'a bölmek aktiviteyi olduğundan düşük gösterirdi. Bunun yerine kaç günün eksik olduğu ayrıca ve açıkça yazılır.

## Eksik veri nasıl ele alınıyor?

| Durum | Hesaplamada | Grafikte | Raporda |
|---|---|---|---|
| O gün hiç kayıt yok | Ortalamalara girmez; aktivite "bilinmiyor" (null) | Çizgi **kesilir**, sütun yerine gri kısa çizgi | "30 günün 12 gününde hiç kayıt yok…" uyarısı, kapsama % |
| Kayıt var ama aktivite yok | Aktivite **0** | Sütun yok (taban) | — |
| Planlanmış ilaç dozu yok | Uyum "—" | İlaç grafiği yerine açıklama | Uyarı |
| Önceki dönemde veri yok | Değişim hesaplanmaz | — | "önceki dönemle karşılaştırılamaz" |
| Hafta 12 öncesi kapatılmış olay | Tepki süresine girmez | — | "N olayın ilk tepki zamanı kayıtlı değil" |
| Henüz görülmemiş olay | Tepki süresine girmez | — | "N olay henüz görülmedi; ortanca kısa görünebilir" (sansürlü veri) |
| Hatırlatma servisi kapalıyken geçen dozlar | Onay kaydı oluşmadığı için planlanan doza **girmez** | — | Bilinen sınır (aşağıda) |
| Dönem bugünü kapsıyor | Bugün de dahil | — | "Bugünün değerleri değişebilir" |

## Grafik tasarımı

- **Tek seri = tek renk** (`#257de0`), lejant yok; başlık neyin çizildiğini söyler. Durum renkleri (kırmızı/yeşil) yalnızca değişim metninde ve her zaman ok + "iyileşme/kötüleşme" sözcüğüyle birlikte kullanılır (renk tek başına anlam taşımaz).
- **Tek y ekseni.** Ağrı (0–10), ruh hali (1–5) ve uyum (%) farklı ölçeklerde olduğu için **ayrı grafiklerdir**; çift eksenli grafik iki ölçeğin keyfi hizalanmasıyla sahte ilişki gösterirdi.
- **Ruh hali ters çizilir:** veri 1 = çok iyi; grafikte "yukarısı iyi" olsun diye 6 − değer çizilir, eksen etiketleri gerçek adlarla yazılır (Çok iyi … Çok kötü).
- **İnce işaretler:** 2 px çizgi, en çok 24 px sütun, 4 px yuvarlak uç, sütunlar arası en az 2 px boşluk, silik ızgara. Referans çizgisi (dönem ortalaması) kesikli ve ikincil renkte, adı ve değeriyle.
- **Etkileşim:** her gün için tam yükseklikte görünmez alan; üzerine gelince ipucu ("12 Aralık Cum: 2 dozdan 1 alındı (%50)").
- **Erişilebilirlik:** her SVG `role="img"` + açıklayıcı `aria-label`; altta aynı verinin tablosu (`<details>`, yazdırırken açılır); sayılar tablo sütunlarında eşit genişlikli rakamlarla.
- **Sunucu tarafı neden?** Ek kütüphane yok (bağımlılık ve güvenlik yüzeyi küçük), JavaScript kapalıyken ve yazdırırken de görünür, birim testle doğrulanabilir (ör. "boş gün çizgiyi böler", "sayılar kültürden bağımsız noktalı yazılır": Türkçe bölgede `1,5` SVG koordinatını bozardı).

## Bildirim geçmişi ve saklama

- Her bildirim kaydı: planlanma zamanı (artık uygulama saatinden, önceden `DateTime.Now` idi; düzeltildi), gönderim zamanı, alıcı, durum (Bekliyor / Gönderildi / Başarısız / Gönderilmedi), deneme sayısı, hata, tekrar (yükseltme) bayrağı.
- **Saklama süresi 180 gün.** `BildirimTemizlikServisi` açılışta ve 24 saatte bir, süresi dolmuş ve **işlemi bitmiş** bildirimleri tek SQL `DELETE` ile siler. Bekleyen bildirim ne kadar eski olursa olsun silinmez; olayın kendisi silinmez (rapor olaydan hesaplanır). Gerekçe: bildirim kaydı kimin hangi telefona ne zaman haber aldığını içerir; amaç (teslim sorunu ayıklama, son aylara bakış) için gereğinden uzun tutulmaz (KVKK ölçülülük ilkesi).
- Sorgular `IX_Bildirim_Olusturma` indeksini kullanır; sayfalama veritabanında yapılır (`Skip/Take` + `COUNT`). Son sayfadan büyük sayfa istenirse son sayfa gösterilir.

## Dışa aktarma (CSV)

- Ayraç `;`, UTF-8 + BOM, sayılar `tr-TR` (ondalık virgül): Türkçe Excel'de çift tıkla doğru açılır.
- **CSV / formül enjeksiyonu:** olay açıklaması gibi kullanıcıdan gelen bir metin `=`, `+`, `-`, `@` ile başlıyorsa Excel onu formül olarak çalıştırabilir (ör. `=HYPERLINK(...)`). Bu hücrelerin başına `'` eklenir; testte `=cmd|' /C calc'!A0` örneği metin olarak çıkıyor.
- Bildirim CSV'si en çok 5.000 satır (sunucu belleği); fazlası varsa `X-Kesildi: true` başlığı.

## Erişim ve doğrulama

| Kural | Nerede | Test |
|---|---|---|
| Rapor/geçmiş: yalnızca yönetici ve bakıcı; yaşlı giremez | `[Authorize(Roles = Yönetici,Bakıcı)]` | Sayfa testi |
| Bakıcı yalnızca kendi yaşlısının raporu / bildirimleri | `RaporManager` (veri okunmadan önce) + sorgu düzeyinde süzgeç | Servis + sayfa + CSV testleri |
| Dönem yalnızca 7/30/90 | Sayfa (400) + kural (`ArgumentException`) | İkisi de |
| Tarih aralığı: bitiş > başlangıç; geçersiz durum değeri | Servis / model bağlama | Sayfa testi |
| Tepki olaydan önce olamaz | `CK_Olay_GorulmeZamani` + kod | Veritabanı testi |

## Diğer modüllerle entegrasyon

- Hafta 6–7 verisi (onaylar, günlük durum, aktivite) → uyum, ağrı, ruh hali, aktivite göstergeleri.
- Hafta 8–11 olayları ve bildirimleri → olay göstergeleri, tepki süresi, bildirim geçmişi; yükseltme (Hafta 11) "tekrar" rozetiyle.
- Uçtan uca: `Hafta12_AcilBildirimiGecmisteGorunur_RaporTepkiSuresiniVeGrafikleriGosterir_CsvIndirilir`: Elif bildirim konusu tanımlar → Ayşe acil → bildirim gönderilir → Elif "Gördüm" → bildirim geçmişinde "Gönderildi" ve CSV'de görünür → raporda tepki süresi ve grafikler, rapor CSV'sinde olay sayısı.

## Sözlü sınav soruları

**Hangi göstergeleri seçtin, neden?**
Bir yakının "annem nasıl?" sorusuna cevap veren beş boyut: ilacını alıyor mu (uyum), ağrısı/ruh hali nasıl (öznel iyilik), hareket ediyor mu (aktivite), sorun çıktı mı (olaylar), biz zamanında baktık mı (tepki süresi). Hepsi önceki dönemle karşılaştırılır; tek başına "%70" bir şey söylemez, "%90'dan %70'e" söyler.

**Bildirim geçmişini nasıl saklıyorsun?**
`Bildirimler` tablosunda, olay ve alıcıyla ilişkili; olay silinirse bildirimler de silinir, alıcı silinirse kayıt kalır ve alıcı boşalır. 180 gün sonra işlemi bitmiş kayıtlar her gün çalışan bir arka plan görevinde tek SQL sorgusuyla silinir. Bekleyen kayıt silinmez; olay silinmez, bu yüzden rapor eski dönemler için de olay sayısını gösterebilir.

**Metrikler nasıl hesaplanıyor?**
`BakimRaporuKurallari.Hesapla`: veritabanından dönemin (ve önceki dönemin) ham kayıtları bir kez okunur, tüm toplama bellekte saf fonksiyonla yapılır. Bu sayede her formül veritabanı olmadan test edilir (ör. 4 dozdan 1 zamanında + 1 geç → %50). Veri miktarı bir yaşlı için 180 günde birkaç bin satır, bellekte toplamak SQL `GROUP BY`'dan daha okunur ve test edilebilir. Çok yaşlılı toplu raporda SQL'e taşınması gerekir (bilinen sınır).

**Görsel hangi veriden üretiliyor?**
`GunlukDeger` serisinden: her gün için planlanan/alınan doz, o günün son durum kaydındaki ruh hali/ağrı, aktivite dakikası. Grafik ile tablo aynı seriden üretilir, bu yüzden tutarlıdır. Grafik HTML'e gömülü SVG'dir, CSV aynı seriyi yazar.

**Eksik veri sonuçları nasıl etkiler?**
Eksik günü 0 saymak en tehlikeli hata olurdu: hiç kayıt girmeyen bir yaşlı "aktivitesi sıfır" diye görünür ya da ortalama ağrı düşük çıkar. Bu yüzden eksik gün `null`: ortalamaya girmez, grafikte boşluk bırakır, CSV'de boş hücredir ve raporun başında "30 günün 12 gününde kayıt yok" diye açıkça yazar. Henüz görülmemiş olaylar tepki süresine giremez; bu ortancayı kısa gösterebilir, bu da uyarıda yazılıdır.

## Teorik kavramlar

- **Toplama sorguları (aggregation):** `COUNT`, `SUM`, `AVG`, ortanca (SQL'de doğrudan yok, `PERCENTILE_CONT`), `GROUP BY` gün/tür. Burada SQL'den dönem kayıtları alınır, toplama C# LINQ'te yapılır (`GroupBy`, `ToLookup`, `Sum`, `Average`).
- **Görselleştirme:** biçim veriye göre seçilir (zamanla değişim → çizgi; günlük miktar → sütun; kategori karşılaştırma → sıralı yatay çubuk; tek sayı → gösterge kutusu). Çift eksenden, renk tek başına anlamdan ve eksik veriyi sıfır çizmekten kaçınılır.
- **Zamanlama (scheduling):** `BackgroundService` + `PeriodicTimer`; her turda yeni DI kapsamı (scope), tur hatası servisi durdurmaz. Alternatifleri (Hangfire, Quartz, işletim sistemi zamanlayıcısı) tek sunuculu bu uygulama için gereksiz.
- **Sansürlü veri:** henüz gerçekleşmemiş bir olayın süresi bilinmez (ör. görülmemiş olay); dışarıda bırakmak ölçüyü yanlı yapar, bu yüzden sayısı raporda yazılır.

## Bilinen sınırlar

- Rapor tek yaşlı içindir; tüm yaşlıların karşılaştırmalı özeti (yönetici paneli) yok.
- Hatırlatma servisi kapalıyken geçen dozlar için onay kaydı oluşmaz; bu dozlar "planlanan"a da girmez (uyum olduğundan iyi görünebilir).
- Zamanlanmış rapor gönderimi (ör. her pazartesi yakına özet bildirim) yok; rapor istek üzerine üretilir.
- PDF, tarayıcının "PDF olarak kaydet" özelliğiyle alınır; sunucu tarafında PDF üretilmez.
- 90 günlük raporda x ekseni yalnızca ilk/orta/son günü yazar; ayrıntı ipucunda ve tabloda.

## Yapay zekâ kullanımı

Ayrıntı: [Yapay Zekâ Kullanım Günlüğü → Hafta 12](YapayZekaGunlugu.md#hafta-12-ayrıntısı).
