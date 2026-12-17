# Yapay Zekâ Bileşeni: Aktivite Anomali Tespiti (Hafta 10)

Sürüm: `0.3.0`. Kural tabanlı uyarılar (uzun sessizlik, art arda kaçırılan doz, filtre ve toplu kapatma) ayrı dokümanda: [Anomali.md](Anomali.md).

## Amaç

Tek bir kötü gün değil, **örüntü değişikliği** yakalanmak isteniyor: yaşlının son haftası bir önceki haftadan belirgin biçimde kötüyse (ilaçları aksatıyor, ağrısı artıyor, daha az hareket ediyor, ruh hali düşüyor) yakın **erken uyarılır**. Tek tek kayıtlara bakan kurallar (Hafta 7) bunu görmez, çünkü her gün tek başına "normal" sınırın içinde kalabilir.

Bu bir **erken uyarıdır, tıbbi değerlendirme değildir**. Panelde ve istemde açıkça yazılıdır.

## Akış

```
AktiviteKaydi (14 gün)
   │  1) OzetCikar          → anonim sayısal özet (son 7 gün / önceki 7 gün)
   │  2) KuralUygula        → sabit eşikli sinyaller + kural düzeyi        (her zaman çalışır)
   │     veri yetersiz mi? ─── evet → model çağrılmaz, sonuç "Yok", gerekçe "veri eksikliği"
   │  3) IstemOlustur       → sistem istemi + özet JSON + kural sinyalleri
   │     Claude API (claude-opus-5-5, yapılandırılmış JSON çıktı)
   │  4) YanitiDogrula      → biçim, sözlük, tutarlılık, dayanak, güvenlik
   │     geçersiz / boş / hata / ret ─── kural sonucu (YedekKural), neden kaydedilir
   │  5) SonDuzey           → model kuraldan en çok ±1 düzey; kural Yüksek ise düşürülemez
   ▼
AktiviteAnalizi kaydı  ──(Orta/Yüksek, 7 günde bir)──► Olay "Aktivite örüntüsü değişti" ──► Genel Bakış
```

Saatte bir `AktiviteAnalizServisi` son 24 saatte analiz edilmemiş yaşlıları (en eskiden başlayarak, turda en çok 20) analiz eder. Bakıcı "Aktivite analizi" sayfasından hemen analiz ettirebilir.

## Dosyalar

| Katman | Dosya | Görev |
|---|---|---|
| Entities | `Concrete/AktiviteAnalizi.cs`, `Enums/RiskDuzeyi.cs`, `Enums/AnalizKaynagi.cs`, `OlayTuru.AktiviteOruntusu` | Analiz kaydı ve sonuç türleri |
| DataAccess | `IAktiviteAnaliziRepository` / `EfAktiviteAnaliziRepository`, migration `AktiviteAnalizi` | Son analiz zamanları, yaşlı başına son analiz |
| Business | `Kurallar/AktiviteAnalizKurallari.cs` | Özet, kural, istem, JSON şeması, doğrulama, birleştirme (saf fonksiyonlar) |
| Business | `YapayZeka/AktiviteOzeti.cs`, `YapayZeka/IYapayZekaAnalizcisi.cs` | Veri türleri ve model istemcisi arayüzü |
| Business | `Concrete/AktiviteAnalizManager.cs` | Akışı yürütür, sahiplik denetimi, olay açma |
| Sunum | `Entegrasyon/ClaudeAnalizcisi.cs` | Claude API istemcisi (resmî `Anthropic` NuGet paketi) |
| Sunum | `Servisler/AktiviteAnalizServisi.cs` | Saatlik zamanlayıcı |
| Sunum | `Pages/Analiz/Index` | Sonuç, kaynak, gerekçe, öneri, "Şimdi analiz et" |
| Test | `AktiviteAnalizTestleri.cs`, `UctanUcaTestleri` (Hafta 10 adımı), `SahteYapayZeka` | 81 test (sahte model ve sahte HTTP; gerçek API'ye çıkılmaz) |

## 1. Veri hazırlama (özet)

Modele **yalnızca sayılar** gider. Her dönem için:

| Alan | Anlamı |
|---|---|
| `kayitli_gun` | Yaşlının ya da bakıcının kayıt bıraktığı gün sayısı (sistemin yazdığı "Kaçırıldı" sayılmaz) |
| `planlanan_doz`, `alinan_doz`, `atlanan_doz`, `kacirilan_doz`, `ilac_uyumu_yuzde` | Yalnızca **ilaç** hatırlatmaları; doz yoksa yüzde `null` |
| `durum_bildirimi`, `ort_ruh_hali` (1 çok iyi … 5 çok kötü), `ort_agri`, `en_yuksek_agri` | Günlük durum bildirimleri; bildirim yoksa `null` |
| `aktivite_dakika`, `aktivite_sayisi` | Yürüyüş, egzersiz, sosyal vb. |

**`null` ile `0` ayrımı bilinçli:** "ağrı bildirmedi" ile "ağrısı 0" aynı şey değildir. İstem de modele `null`'ı kötüleşme saymamasını söyler.

## 2. Kural sinyalleri (yedek ve alt sınır)

| Ölçü | Koşul | Sinyal |
|---|---|---|
| Veri | Son 7 günde 3 günden az kayıt | Analiz yok, "veri eksikliği" (model çağrılmaz) |
| İlaç uyumu | İki dönemde de ≥ 4 doz; düşüş ≥ 30 puan / ≥ 15 puan | Yüksek / Orta |
| İlaç uyumu | Son dönem ≥ 4 doz ve uyum < %50 | Orta |
| Ağrı | İki dönemde ≥ 2 bildirim; ortalama artışı ≥ 3 / ≥ 2 | Yüksek / Orta |
| Ruh hali | İki dönemde ≥ 2 bildirim; ortalama artışı ≥ 1,5 / ≥ 1 | Orta / Düşük |
| Aktivite | Önceki ≥ 60 dk; son/önceki ≤ 0,4 / ≤ 0,6 | Orta / Düşük |
| Durum bildirimi | Önceki ≥ 4; son, öncekinin yarısından az | Düşük |
| Birleşik | 3 ayrı ölçüde Orta sinyal | Yüksek |

Eşikler `AktiviteAnalizKurallari` başında sabit olarak durur; değiştirmek için tek yer.

## 3. İstem tasarımı

Sistem istemi `AktiviteAnalizKurallari.SistemIstemi` sabitinde (tam metin: [YapayZekaGunlugu.md → Hafta 10](YapayZekaGunlugu.md#hafta-10-ayrıntısı)). Tasarım kararları:

- **Rol ve sınır:** "Erken uyarı, tıbbi değerlendirme değil." Teşhis, ilaç başlatma/bırakma, doz değiştirme yasak.
- **Verinin anlamı açıkça:** ruh halinde büyük değerin kötü olduğu, `null`'ın "kayıt yok" olduğu yazılı. Ruh hali ölçeği ters yönlü (1 iyi, 5 kötü) olduğu için yazılmazsa yanlış okunma riski var.
- **Düzeylerin tanımı:** yok / düşük / orta / yüksek her biri bir cümleyle ve **yakının ne yapması gerektiğiyle** tanımlı (izle / ara / aynı gün ilgilen).
- **Yanlış alarm uyarısı:** "Küçük sayılardan doğan büyük yüzde farkları tek başına orta/yüksek gerekçesi değildir."
- **Kural sinyalleri istemde:** model sinyalleri görür ama "yalnızca tekrarlama, birlikte ne anlattıklarını değerlendir" denir. Modelin katkısı sinyallerin **birleşimini** yorumlamak ve yakına okunur bir gerekçe/öneri yazmaktır.
- **Çıktı biçimi iki kez sabitlenir:** API'de yapılandırılmış çıktı (JSON şeması, `additionalProperties: false`, `enum`) ve istemde yazılı kurallar. Yine de çıktıya güvenilmez, doğrulanır.

Model ayarları: `claude-opus-5-5`, `effort: low` (sınıflandırma işi; düşük çaba daha hızlı ve ucuz), `max_tokens: 4000`, 60 sn zaman aşımı, SDK'nın 2 otomatik yeniden denemesi. `fallbacks: "default"` (beta `server-side-fallback-2026-07-01`): model bir güvenlik kategorisinde reddederse API aynı isteği önerilen yedek modelle aynı çağrı içinde yeniden çalıştırır; yine reddedilirse `stop_reason: refusal` gelir ve kural sonucu kullanılır.

## 4. Çıktı doğrulama

`YanitiDogrula` sırayla şunlara bakar; ilk hatada yanıt reddedilir ve **neden** analiz kaydına yazılır:

| Denetim | Örnek red nedeni |
|---|---|
| Boş / JSON değil / nesne değil | "Yanıt JSON değil." |
| Alan ve tür | `anomali_var` true/false değil, `duzey` sözlük dışında ("kritik"), `gerekceler` dizi değil |
| Sözlük | Bilinmeyen gerekçe alanı ("uyku") |
| Uzunluk ve sayı | 5'ten fazla gerekçe, 300 karakteri aşan metin, boş açıklama |
| İç tutarlılık | `anomali_var: false` ama düzey "orta"; `true` ama düzey "yok" ya da gerekçe yok |
| **Dayanak** | Hiç ağrı bildirimi yokken "ağrı arttı" gerekçesi (uydurma) |
| **Güvenlik** | Gerekçe ya da öneride ilaç/doz değiştirme ("dozunu artırın", "ilacını kesin") |

Model düz metin, kod bloğu içinde JSON ya da şemaya uymayan bir şey dönerse kod bloğu ayıklanır, gerisi reddedilir. Testte 19 farklı geçersiz yanıt türü tek tek denenir.

## 5. Birleştirme ve yanlış alarm

```
SonDuzey(kural, model) = kural Yüksek ise Yüksek
                         değilse model, [kural−1, kural+1] aralığına kırpılmış
Olay açılır mı?          = SonDuzey ≥ Orta  ve  bu yaşlıya son 7 günde örüntü olayı açılmamış
```

- Kural hiçbir şey görmezken model "yüksek" derse sonuç **Düşük** olur: panelde görünür, **olay açılmaz** (yanlış alarm sınırı).
- Kural Yüksek iken model "yok" derse sonuç yine **Yüksek**; kuralın Orta ve üstü sinyalleri gerekçelere eklenir (model kritik bir sinyali gizleyemez).
- Model bir düzey yükseltebilir ya da indirebilir: kuralın tek tek eşiklerle göremediği birleşimi (ya da gürültüyü) değerlendirmesi buradan gelir.

## Erişim

| Kim | Ne yapabilir |
|---|---|
| Bakıcı | Yalnızca kendisine atanmış yaşlıların analizlerini görür ve analiz ettirir. Başka yaşlının kimliği formla gönderilirse serviste `UnauthorizedAccessException` → 403 (test edildi). |
| Yönetici | Tüm yaşlılar. |
| Yaşlı | Sayfaya giremez (yaşlıya "anomali" etiketi göstermek kaygı yaratır; bilgi yakına gider). |

## Diğer modüllerle entegrasyon

- **Girdi:** Hatırlatma onayları (Hafta 6), günlük durum ve aktivite kayıtları (Hafta 7).
- **Çıktı:** `Olay` (`AktiviteOruntusu`) → Genel Bakış'ta filtre, görüldü/çözüldü, toplu kapatma (Hafta 8, 10). Hafta 11'de olay bildirimleri yakınlara gönderilecek.
- **Uçtan uca:** `UctanUcaTestleri.Hafta10_YapayZekaAnaliziOruntuOlayiAcar_BakiciGerekceyiGorur`: kayıtlar → bakıcı "Şimdi analiz et" → istemde ad/hastalık yok → sayfada kaynak, gerekçe, öneri → Genel Bakış'ta olay.

## Gizlilik ve etik

- **Veri en aza indirme:** modele ad, soyad, kimlik, telefon, adres, doğum tarihi, kronik hastalık, acil durum notu ve serbest metin notlar **gitmez** (test: `Istem_KisiselVeriIcermez_YalnizcaSayisalOzetGider`). Yalnızca 14 günlük sayısal özet gider.
- **Saydamlık:** panelde kaynağın "Yapay zekâ + kural", "Kural" ya da "Kural (yapay zekâ yanıtı kullanılamadı)" olduğu, model ile kural farklıysa her ikisi gösterilir.
- **İnsan karar verir:** sistem yalnızca uyarır ve "arayın" gibi bir adım önerir; olayı bakıcı değerlendirir ve kapatır.
- **İzlenebilirlik:** her analizde özet, kural düzeyi, ham model yanıtı (kısaltılmış), hata nedeni ve model adı saklanır.
- **Anahtar güvenliği:** API anahtarı repoda yok (`dotnet user-secrets` ya da `ANTHROPIC_API_KEY`).
- **Sınır:** anonim olsa da sağlık örüntüsü verisi üçüncü taraf bir servise gider. Gerçek kullanımda kullanıcıdan açık rıza alınmalı ve sağlayıcının veri saklama koşulları KVKK açısından değerlendirilmelidir. Projede yalnızca sentetik veri kullanılır.

## Çalıştırma

```bash
# Anahtarla (geliştirme makinesi; anahtar repoya girmez)
dotnet user-secrets set "YapayZeka:ApiKey" "<anahtar>" --project yaslibakimapp
# ya da ortam değişkeni:  ANTHROPIC_API_KEY=<anahtar>
# ya da "ant auth login" ile oturum açıp appsettings'te YapayZeka:OturumProfiliKullan = true
dotnet ef database update --project YasliBakim.DataAccess --startup-project yaslibakimapp
dotnet run --project yaslibakimapp
```

Anahtar yoksa uygulama yine çalışır; sayfada "Yapay zekâ bileşeni kapalı" yazar ve analiz kuralla yapılır.

Demo: bakıcı olarak giriş → **Aktivite analizi** → bir yaşlıda **Şimdi analiz et** → sonuç, kaynak, gerekçeler. Orta/Yüksek ise Genel Bakış'ta "Aktivite örüntüsü değişti" olayı.

## Sözlü sınav soruları

**Normal örüntüyü nasıl tanımladın?**
Yaşlının kendi önceki 7 günü. Herkese tek bir "normal" uygulamak yanlış olurdu: ağrısı hep 5 olan biri için 5 normal, hep 1 olan için 5 belirgin bir değişiklik. Karşılaştırmayı aynı kişinin bir önceki haftasıyla yapıyorum. Ölçüler ilaç uyumu, ortalama ağrı ve ruh hali, aktivite dakikası ve durum bildirme sıklığı. 7 gün, hafta içi/hafta sonu farkını eşitlediği için seçildi.

**Yanlış alarmı nasıl azalttın?**
Beş yerde: (1) son 7 günde 3 günden az kayıt varsa hiç karar verilmiyor; (2) küçük sayılarda yüzde karşılaştırması yapılmıyor (2 dozdan 1'i "%50 düşüş" sayılmıyor); (3) ağrı/ruh hali için dönem başına en az 2 bildirim aranıyor; (4) model kural hiçbir şey görmezken tek başına olay açtıramıyor (en fazla "Düşük"); (5) aynı yaşlıya 7 gün içinde ikinci örüntü olayı açılmıyor. İstemde de "tek ölçüdeki hafif dalgalanma orta/yüksek gerekçesi değildir" yazıyor.

**İstemini nasıl tasarladın?**
Rol + sınır (erken uyarı, teşhis yok), verinin anlamı (ölçek yönü, `null`), düzeylerin yakının yapacağı işle tanımı, yanlış alarm uyarısı, kural sinyalleri ve çıktı kuralları. Çıktı biçimini istemle değil API'nin yapılandırılmış çıktı özelliğiyle (JSON şeması) zorladım; istem yalnızca içeriği yönlendiriyor. Kişisel veri istemde yok.

**AI çıktısı hatalıysa?**
Hata türüne göre: çağrı başarısızsa (zaman aşımı, 401, 429, 5xx, ağ, ret) istemci istisna fırlatmaz, nedeni döner. Yanıt geldiyse yedi aşamalı doğrulamadan geçer; geçmezse kural sonucu kullanılır, kaynak "Kural (yapay zekâ yanıtı kullanılamadı)" olur ve neden kayda yazılır. Doğrulamadan geçen ama yanlış olan bir karar ise ±1 düzey sınırıyla etkisi sınırlanır; kuralın Yüksek sinyali hiçbir durumda düşürülemez.

**AI olmadan yapabilir miydin, farkı ne?**
Evet, kural katmanı zaten tek başına çalışıyor (anahtar yokken sistem böyle çalışıyor). Fark: kural her ölçüye ayrı eşikle bakar, modele ise birleşimi yorumlatıyorum. Örneğin "ağrı biraz arttı + hareket azaldı + ruh hali düştü" her biri eşiğin altında kalabilir ama birlikte anlamlıdır; tersine kural bir eşiği küçük farkla geçtiğinde model bunu gürültü sayıp bir düzey indirebilir. Model ayrıca yakına sayı listesi yerine okunur bir gerekçe ve somut bir öneri yazıyor. Bedeli: maliyet, gecikme, dış servis bağımlılığı ve gizlilik; bu yüzden günde bir analiz, anonim özet ve kural yedeği var.

## Teorik kavramlar

- **LLM API:** Modele HTTP ile istek (Messages API) gönderilir; resmî C# SDK'sı kimlik doğrulama, yeniden deneme, zaman aşımı ve tipli hata sınıflarını sağlar.
- **Yapılandırılmış çıktı:** API, yanıtı verilen JSON şemasına uyacak biçimde üretir. Biçim hatasını azaltır, içerik hatasını (uydurma, tutarsızlık) önlemez; bu yüzden doğrulama yine gerekli.
- **Çıktı doğrulama:** Model çıktısı güvenilmeyen girdi gibi ele alınır: biçim → sözlük → tutarlılık → dayanak → güvenlik.
- **Halüsinasyon:** Modelin veride olmayan bir şeyi gerçekmiş gibi yazması. "Dayanak" denetimi bunun bir türünü yakalar.
- **Yedek (fallback) tasarımı:** AI bileşeni çekirdek işlevdir ama tek nokta değildir; başarısızlıkta sistem daha basit ama güvenilir yönteme düşer.
- **Etik/gizlilik:** veri en aza indirme, saydamlık, insanın döngüde kalması, açık rıza, izlenebilirlik.

## Bilinen sınırlar

- Gerçek API ile canlı deneme proje anahtarı olmadığı için yapılmadı; istemci sahte HTTP yanıtlarıyla test edildi (istek gövdesi: model, şema, çaba, yedek model; yanıt: metin, ret, 401). Anahtar tanımlanınca "Şimdi analiz et" ile denenebilir.
- Eşikler literatürden değil, makul varsayımlarla seçildi; gerçek veriyle ayarlanmalı.
- Analiz yalnızca bir önceki haftayla karşılaştırır; uzun dönem (ör. aylık) eğilim yok.
- Örüntü olayı için yakınlara harici bildirim henüz gitmiyor (Hafta 11).

## Yapay zekâ kullanımı

Ayrıntı: [Yapay Zekâ Kullanım Günlüğü → Hafta 10](YapayZekaGunlugu.md#hafta-10-ayrıntısı).
