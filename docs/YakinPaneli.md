# İleri Modül: Yakın Paneli ve Acil Durum Modülü (Hafta 11)

Sürüm: `0.4.0`. Önceki modüller olayları **üretiyordu** (acil buton, kaçırılan doz, sessizlik, haftalık analiz). Bu modül, üretilen olayların **doğru kişiye, doğru zamanda ulaşmasını** ve yakının tek bakışta durumu görmesini sağlar.

## Ne eklendi?

1. **Yakın paneli:** Genel Bakış'ın başında her yaşlı için bir **durum kartı** (Acil / Dikkat / İzlenmeli / İyi), menüde **açık olay rozeti**, sayfanın **kendiliğinden yenilenmesi**.
2. **Acil durum tetikleyici ve yükseltme:** acil olay **5 dakika** içinde hiçbir yakın tarafından "Gördüm" denmezse tüm yakınlara **tekrar (yükseltme) bildirimi** gider. Bir kez yapılır; biri görünce durur.
3. **Bildirim yönetimi:** her yakın "hangi seviyeden itibaren bildirilsin" tercihini seçer. Acil buton dışındaki olaylar (kaçırılan ilaç, uzun sessizlik, kötü gün, haftalık analiz) artık yakınlara da bildirilir; acil buton tercihten bağımsız her zaman gider.

## Akış

```
Olay oluşur (herhangi bir modül)                    Acil buton
   │  BildirimPlanlandi = false                        │  bildirimler olayla aynı işlemde (Hafta 9), BildirimPlanlandi = true
   ▼                                                   ▼
BildirimGondericiServisi (10 sn'de bir tur):
   1) OlayBildirimleriniPlanlaAsync  → her yakın için BildirimGerekirMi? → "Bekliyor" bildirim; olay işaretlenir
   2) AcilYukseltmeleriIsleAsync     → 5 dk'dır "Açık" acil olay → tüm yakınlara YukseltmeMi = true bildirim; YukseltmeZamani
   3) BekleyenleriGonderAsync        → ntfy (Hafta 9: yeniden deneme, hata yönetimi); yükseltmede başlık "TEKRAR – ACİL: …"
```

Olay üreten modüller (anomali, hatırlatma takibi, aktivite analizi) değiştirilmedi: bildirim planlaması tek yerde, "giden kutusu" mantığıyla yapılıyor. Yeni bir olay türü eklendiğinde bildirimi kendiliğinden gelir.

## Dosyalar

| Katman | Dosya | Görev |
|---|---|---|
| Entities | `Bakici.EnAzBildirimSeviyesi`, `Olay.BildirimPlanlandi`, `Olay.YukseltmeZamani`, `Bildirim.YukseltmeMi` | Tercih, planlama işareti, yükseltme anı |
| DataAccess | `IOlayRepository`: `GetBildirimiPlanlanmamisAsync`, `GetYukseltmeAdaylariAsync`, `GetAcikOlayOzetiAsync`; migration `YakinPaneliVeAcilDurum` | Sorgular; `CK_Bakici_BildirimSeviyesi`, süzgeçli indeks `IX_Olay_BildirimPlanlanmamis` |
| Business | `Kurallar/BildirimKurallari.cs` (Hafta 11 bölümü) | `BildirimGerekirMi`, `YukseltmeGerekirMi`, `AcilYukseltmeSuresi`, yükseltme mesajı |
| Business | `Kurallar/YakinPaneliKurallari.cs` | Kart durumu (`GenelDurum`), "3 saat önce" metni, yenileme aralığı |
| Business | `BildirimManager` (+3 metot), `YakinPaneliManager` | Planlama, yükseltme, tercih; kartlar ve rozet |
| Sunum | `Pages/Index` (kartlar + otomatik yenileme), `ViewComponents/AcikOlayRozeti`, `Pages/Hesap/Bildirim` (tercih formu) | Arayüz |
| Sunum | `Servisler/BildirimGondericiServisi` | Turda: planla → yükselt → gönder |
| Test | `YakinPaneliTestleri.cs` (36 test), `UctanUcaTestleri` Hafta 11 adımı | Kurallar, servis, sayfa, uçtan uca |

## Veri modeli ve ilişkiler

```
Yasli 1──N YasliBakici N──1 Bakici (EnAzBildirimSeviyesi)
  │                              │
  1                              1
  N                              N
 Olay (BildirimPlanlandi, YukseltmeZamani) 1──N Bildirim (YukseltmeMi, Durum, DenemeSayisi)
```

- Bir olay için yakın başına **en fazla iki** bildirim olur: ilk bildirim ve (acilde) yükseltme.
- **İlgili kayıtların yönetimi:** olay silinirse bildirimleri de silinir (cascade); yakın silinirse aldığı bildirimlerin geçmişi korunur, alıcı alanı boşalır (Hafta 9); yaşlı silinirse olaylar ve bildirimler gider.
- **Migration'da mevcut veri:** eski olaylar `BildirimPlanlandi = true` sayılır (yoksa ilk açılışta geçmiş tüm olaylar için yakınlara toplu bildirim giderdi); mevcut yakınların tercihi "Yüksek". Bu iki varsayılan migration'a elle yazıldı. Örnek veri de aynı nedenle olaylarını "planlandı" işaretler.

## İş kuralları ve doğrulama

| Kural | Nerede | Test |
|---|---|---|
| Acil buton her yakına, tercihten bağımsız | `BildirimGerekirMi` | `BildirimGerekirMi_TercihVeAcilKurali` (6 durum) |
| Diğer olaylar `Seviye ≥ EnAzBildirimSeviyesi` ise | `BildirimGerekirMi` | Aynı + `Planlama_YalnizcaTercihiUyanYakina...` |
| Bir olay bir kez planlanır; çözülmüş olay için bildirim yok; yakını olmayan yaşlının olayı da işaretlenir (sonsuz döngü yok) | `OlayBildirimleriniPlanlaAsync` | 3 test |
| Yükseltme: yalnızca acil, yalnızca hâlâ "Açık", en az 5 dk, bir kez | `YukseltmeGerekirMi` + repository sorgusu | Sınır testi (4:59 / 5:00 / görüldü / zaten yükseltildi / acil değil) |
| Tercih geçerli bir seviye olmalı | Servis (`ArgumentException`) + veritabanı CHECK + sayfa (model bağlama) | Servis, veritabanı ve sayfa testleri |
| Kart durumu en kötü sinyalden: acil olay → Acil; Yüksek+ olay, 12 sa sessizlik ya da Orta+ analiz → Dikkat; açık olay, hiç kayıt yok ya da Düşük analiz → İzlenmeli | `GenelDurum` | 8 durum |

Kurallar `static` sınıflarda, saf fonksiyon: veritabanı olmadan test edilir, sözlü sınavda tek dosyadan gösterilir.

## Erişim kontrolü

- **Panel ve rozet:** bakıcının görmediği yaşlının verisi sorguya hiç girmez (`bakiciId` filtresi repository'de). Yönetici her şeyi görür, olay işaretleyemez (Hafta 7 ilkesi).
- **Tercih:** yalnızca `Bakici` rolü; bakıcı kimliği oturumdaki claim'den gelir, formdan bakıcı kimliği alınmaz (başkasının tercihi değiştirilemez). Yaşlı sayfaya giremez (test edildi).
- **"Gördüm":** Hafta 8'deki sahiplik denetimi aynen geçerli; yükseltmeyi yalnızca o yaşlının yakını durdurabilir.
- CSRF: tüm POST formlarında anti-forgery token (testler token'la gönderir).

## Arayüz

- **Kartlar** renk + simge + metinle durum verir (yalnızca renge dayanmaz; renk körlüğü için). Kart `aria-label`'ı "Ad Soyad: Durum".
- **Rozet** ekran okuyucuya "N açık olay, acil var" diye okunur.
- **Otomatik yenileme** 60 sn'de bir; kullanıcı bir olay seçmişse, bir alana yazıyorsa ya da sekme arka plandaysa yenilemez. Anahtarla kapatılabilir; tercih tarayıcıda saklanır.

## Diğer modüllerle entegrasyon

- Hafta 6–7 (hatırlatma, günlük durum), Hafta 10 (sessizlik, analiz) olayları → artık yakına bildirim olarak da gidiyor.
- Hafta 9 bildirim altyapısı (ntfy, yeniden deneme, giden kutusu) değişmeden kullanıldı; yalnızca mesaja "TEKRAR" başlığı eklendi.
- Uçtan uca: `Hafta11_AcilGorulmezseYukseltilir_PanelKartiVeRozetGosterir_GordumYukseltmeyiDurdurur` — yaşlı acil → yakının panelinde "Acil" kartı ve kırmızı rozet → 6 dk sonra tüm yakınlara tekrar bildirimi → "Gördüm" → sonraki turda yükseltme yok.

## Çalıştırma / demo

```bash
dotnet ef database update --project YasliBakim.DataAccess --startup-project yaslibakimapp
dotnet run --project yaslibakimapp
```

1. `elif@ornek.test` → **Bildirim ayarları** → konu adı + "Orta ve üstü" → kaydet.
2. `ayse@ornek.test` → Panelim → **Acil**.
3. Elif'in Genel Bakış'ı (en çok 60 sn içinde kendiliğinden yenilenir): Ayşe kartı **Acil**, rozet kırmızı.
4. 5 dakika "Gördüm" demeden beklenirse telefona **"TEKRAR – ACİL"** bildirimi gelir.

## Sözlü sınav soruları

**Acil durum akışını anlat.**
Yaşlı butona basar → olay ve her yakın için "Bekliyor" bildirimi aynı veritabanı işleminde yazılır (yaşlının isteği harici servisi beklemez) → arka plan servisi 10 sn içinde ntfy ile gönderir, geçici hatada yeniden dener → yakın panelde kırmızı kartı ve rozeti görür, "Gördüm" der → 5 dakika içinde kimse görmezse tüm yakınlara bir kez "TEKRAR – ACİL" gider → olay "Çözüldü" ile kapanır.

**Panel erişimi nasıl korunur?**
Üç katman: sayfa `[Authorize(Roles = Yönetici,Bakıcı)]`; bakıcı kimliği istemciden değil oturum claim'inden; sorgular bakıcıya atanmış yaşlılarla sınırlı (görmemesi gereken veri hiç okunmaz). İşlemlerde (Gördüm, Çözüldü, analiz) serviste ayrıca sahiplik denetimi var. Testler başka bakıcının yaşlısının kartının, rozetinin ve olayının görünmediğini doğruluyor.

**Veri modelin nasıl?**
Yaşlı–yakın çoka çok (`YasliBakici`). Olay yaşlıya bağlı; her olayın yakın başına bildirimleri var. Yakının tercihi `Bakici` tablosunda (CHECK ile 1–4). Olayda iki yeni alan: bildirimleri planlandı mı ve yükseltme ne zaman yapıldı. Yükseltme bildirimi ayrı bir bayrakla (`YukseltmeMi`) ayırt edilir; böylece raporlarda (Hafta 12) ilk bildirim ile tekrar ayrılabilir.

**Bir iş kuralı örneği?**
"Acil buton tercihten bağımsız her zaman bildirilir." Yakın "yalnızca Kritik" seçse bile acil gider; çünkü bildirim kapatma, rahatsız edilmeme isteğidir, acili kaçırma isteği değildir. İkincisi: "yükseltme bir kez yapılır": yoksa 10 sn'de bir tekrar bildirimi yağardı.

**Entegrasyonu nasıl yaptın?**
Olay üreten beş yer var; her birine bildirim kodu eklemek yerine "planlanmamış olay" işareti koydum ve planlamayı tek bir arka plan adımına topladım (giden kutusu yaklaşımı). Böylece modüller birbirini bilmiyor, yeni olay türü otomatik bildiriliyor ve bildirim kuralı tek yerde test ediliyor.

## Teorik kavramlar

- **Veri modeli ilişkileri:** 1-N, N-N (ara tablo), silme davranışları (cascade / set null / no action) ve SQL Server'ın çoklu cascade yolu kısıtı.
- **İş kuralı / doğrulama:** üç katmanda doğrulama: arayüz (model bağlama), servis (anlamlı hata), veritabanı (CHECK). Son savunma hattı veritabanıdır.
- **Yükseltme (escalation):** yanıt gelmezse bildirimi genişletme; bir kez ve süreye bağlı.
- **Giden kutusu (outbox):** olayla aynı işlemde yazılan, ayrı bir işçinin gönderdiği mesaj kaydı.

## Bilinen sınırlar

- Yükseltme yalnızca aynı yakın listesine tekrar gider; ikinci kademe (ör. 112 ya da yönetici) yok.
- Otomatik yenileme sayfayı tamamen yeniler (sunucu tarafı); gerçek zamanlı itme (SignalR) yok.
- Sessiz saatler (gece Düşük/Orta olaylarını bekletme) yok; gece olayları seviye tercihine göre hemen gider.

## Yapay zekâ kullanımı

Ayrıntı: [Yapay Zekâ Kullanım Günlüğü → Hafta 11](YapayZekaGunlugu.md#hafta-11-ayrıntısı).
