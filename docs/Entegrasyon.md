# Harici API Entegrasyonu: Konum ve Bildirim (Hafta 9)

Yaşlı acil butona bastığında artık iki şey daha oluyor:

1. Tarayıcıdan **konum** alınıyor ve harici bir servisle (OpenStreetMap **Nominatim**) **adrese** çevriliyor.
2. Yaşlıya atanmış her yakının telefonuna harici bir servisle (**ntfy**) **anlık bildirim** gidiyor.

Harici servis yavaşlasa ya da çökse bile acil buton beklemiyor ve olay kaybolmuyor. Gönderilemeyen bildirim yeniden deneniyor ve sonucu panelde görünüyor.

## Akış

```mermaid
sequenceDiagram
    participant Y as Yaşlı (tarayıcı)
    participant S as Sunucu (Panelim)
    participant DB as Veritabanı
    participant G as BildirimGondericiServisi (10 sn)
    participant N as Nominatim (REST)
    participant T as ntfy (REST)
    participant Yk as Yakının telefonu
    Y->>Y: navigator.geolocation (en çok 5 sn; izin yoksa konumsuz)
    Y->>S: POST /Panelim?handler=Acil (enlem, boylam, doğruluk)
    S->>DB: Olay (Kritik + konum) + her yakın için Bildirim (Bekliyor) — tek transaction
    S-->>Y: "Yakınlarınıza haber verildi"
    G->>DB: Bekleyen ve zamanı gelmiş bildirimler
    G->>N: GET /reverse?lat=..&lon=..&format=jsonv2
    N-->>G: {"display_name": "Kızılay, Çankaya, Ankara…"}
    G->>T: POST / {"topic","title","message","priority":5,"click": harita}
    T-->>G: 200 {"id": "sTnK2X9a"}  ya da 429 / 403 / 5xx / zaman aşımı
    G->>DB: Gönderildi / yeniden dene / Başarısız
    T-->>Yk: Anlık bildirim (dokununca harita açılır)
```

## Dosyalar

| Katman | Dosya | Görev |
|---|---|---|
| Veri modeli | [Bildirim.cs](../YasliBakim.Entities/Concrete/Bildirim.cs), [Olay.cs](../YasliBakim.Entities/Concrete/Olay.cs), [Bakici.cs](../YasliBakim.Entities/Concrete/Bakici.cs) | Yeni tablo `Bildirimler`; olaya `Enlem`, `Boylam`, `KonumDogrulugu`, `Adres`; bakıcıya `BildirimKonusu` |
| Arayüzler | [IBildirimKanali](../YasliBakim.Business/Entegrasyon/IBildirimKanali.cs), [IKonumServisi](../YasliBakim.Business/Entegrasyon/IKonumServisi.cs) | İş katmanı harici servisi yalnızca bu arayüzlerle bilir |
| İş kuralları | [BildirimKurallari.cs](../YasliBakim.Business/Kurallar/BildirimKurallari.cs) | Deneme sayısı, bekleme, konu adı, konum doğrulama, mesaj metni |
| Servis | [BildirimManager.cs](../YasliBakim.Business/Concrete/BildirimManager.cs), [OlayManager.cs](../YasliBakim.Business/Concrete/OlayManager.cs) | Gönderim + sonuç işleme; acil olayda bildirim kayıtları |
| REST istemcileri | [NtfyBildirimKanali.cs](../yaslibakimapp/Entegrasyon/NtfyBildirimKanali.cs), [NominatimKonumServisi.cs](../yaslibakimapp/Entegrasyon/NominatimKonumServisi.cs) | `HttpClient` ile istek, yanıt ayrıştırma, hata sınıflandırma |
| Ayarlar | [EntegrasyonAyarlari.cs](../yaslibakimapp/Entegrasyon/EntegrasyonAyarlari.cs), [appsettings.json](../yaslibakimapp/appsettings.json) | Adres, zaman aşımı; anahtar **burada değil** |
| Arka plan | [BildirimGondericiServisi.cs](../yaslibakimapp/Servisler/BildirimGondericiServisi.cs) | 10 sn'de bir bekleyenleri gönderir |
| Sayfa | [Panelim](../yaslibakimapp/Pages/Panelim.cshtml) | Acil butonda Geolocation API |
| Sayfa | [Hesap/Bildirim](../yaslibakimapp/Pages/Hesap/Bildirim.cshtml) | Bakıcı: konu adı + "Test bildirimi gönder" |
| Sayfa | [Index](../yaslibakimapp/Pages/Index.cshtml) | Olayda konum, "Haritada aç", bildirim durumu |
| Migration | `KonumVeBildirim` | 1 tablo, 5 sütun, 3 CHECK, 1 indeks |
| Test | [BildirimTestleri](../YasliBakim.Tests/BildirimTestleri.cs), [EntegrasyonTestleri](../YasliBakim.Tests/EntegrasyonTestleri.cs), [KonumBildirimSayfaTestleri](../YasliBakim.Tests/KonumBildirimSayfaTestleri.cs) | 35 yeni test (toplam 161) |

## Kullanılan API'ler

### ntfy: anlık bildirim

Neden ntfy: ücretsiz, açık kaynak, Android/iOS uygulaması var, kendi sunucunuza kurulabiliyor. Deneme için kayıt veya anahtar gerektirmiyor; korumalı konular için **Bearer token** ile kimlik doğrulamayı destekliyor. SMS servisleri (Twilio vb.) ücretli ve hesap doğrulaması istiyor.

```http
POST https://ntfy.sh/
Authorization: Bearer tk_...            ← yalnızca anahtar tanımlıysa
Content-Type: application/json

{"topic":"yakin-elif-7f3k9q","title":"ACİL: Ayşe Örnekoğlu","message":"10:42 acil butona bastı. Konum: Kızılay, Çankaya, Ankara. Telefon: 0500 000 10 01",
 "priority":5,"tags":["rotating_light"],"click":"https://www.openstreetmap.org/?mlat=39.92077&mlon=32.85411#map=17/39.92077/32.85411"}
```

| Yanıt | Örnek gövde | Bizim yorumumuz |
|---|---|---|
| 200 | `{"id":"sTnK2X9a","time":…,"event":"message"}` | **Gönderildi**, `id` `Bildirim.HariciId`'ye yazılır (kanıt) |
| 429 | `{"code":42901,"http":429,"error":"limit reached"}` + `Retry-After` | **Geçici**: sunucunun söylediği kadar beklenir |
| 5xx, 408, zaman aşımı, ağ hatası | — | **Geçici**: 30 sn, 60 sn bekleyip yeniden dene |
| 400, 401, 403 | `{"code":40301,"error":"forbidden"}` | **Kalıcı**: konu ya da anahtar yanlış; tekrar denemek sonucu değiştirmez |
| JSON olmayan gövde (vekil sunucunun HTML sayfası) | `<html>…` | Çökmez; yalnızca HTTP kodu yazılır |

**Neden JSON ile gönderim:** ntfy başlığı HTTP başlığıyla (`Title: …`) da alıyor, ama HTTP başlıkları yalnızca ASCII taşıyor. "ACİL: Ayşe" gibi Türkçe karakterli başlık bozulurdu. JSON gövdede bu sorun yok (test: `Ntfy_JsonGovdeyleGonderir_IdyiAyristirir`).

### OpenStreetMap Nominatim: ters kodlama (koordinat → adres)

```http
GET https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=39.92077&lon=32.85411&zoom=18&accept-language=tr
User-Agent: YasliBakim/egitim-projesi

200 {"place_id":…, "display_name":"Gazi Mustafa Kemal Bulvarı, Kızılay Mahallesi, Çankaya, Ankara, …", "address":{…}}
200 {"error":"Unable to geocode"}          ← denizin ortası vb.
```

- **Kullanım politikası:** uygulamayı tanıtan bir `User-Agent` zorunlu ve en fazla **saniyede 1 istek** yapılabiliyor. Bu kural kodda bir kilitle (`SemaphoreSlim`) ve iki istek arasında en az 1 saniye beklenerek uygulandı. Aynı olayın adresi bir turda yalnızca bir kez soruluyor.
- **Ayrıştırma:** yalnızca `display_name` ve `error` alanları okunuyor (küçük bir `record`). Sütun 250 karakter olduğu için uzun adres kısaltılıyor.
- **Sayı biçimi:** koordinatlar `InvariantCulture` ile yazılıyor. Türkçe Windows'ta `39.92` sayısı `39,92` diye yazılır ve servis bunu anlamaz.

## Kimlik doğrulama ve gizli anahtar yönetimi

- `appsettings.json` içinde **anahtar yok**, yalnızca adres ve zaman aşımı var. Depoya giren dosyada gizli bilgi bulunmuyor.
- Anahtar, ASP.NET Core yapılandırma sistemiyle iki yoldan veriliyor (ikisi de depoya girmez):

```bash
# Geliştirme: kullanıcı profilinde saklanır (yaslibakimapp.csproj'daki UserSecretsId)
dotnet user-secrets set "Bildirim:Ntfy:Token" "tk_..." --project yaslibakimapp

# Sunucu / canlı ortam: ortam değişkeni (":" yerine "__")
set Bildirim__Ntfy__Token=tk_...          # Windows
export Bildirim__Ntfy__Token=tk_...       # Linux
```

- Anahtar tanımlı değilse istek anonim gidiyor; herkese açık ntfy konuları için bu yeterli.
- Bakıcının **konu adı** da bir tür paroladır, çünkü adı bilen abone olabilir. Bu yüzden en az 8 karakter isteniyor ve örnek veride hazır konu yok: her bakıcı kendisininkini belirliyor.

## Hata ve zaman aşımı yönetimi

| Durum | Ne oluyor | Nerede |
|---|---|---|
| Harici servis yavaş | İstek başına zaman aşımı (ntfy 10 sn, Nominatim 5 sn) | `CancellationTokenSource.CancelAfter` |
| Geçici hata | En fazla **3 deneme**, aralarında 30 sn → 60 sn (katlanarak artan bekleme) | `BildirimKurallari.BeklemeSuresi` |
| Hız sınırı (429) | Sunucunun `Retry-After` süresine uyulur | `NtfyBildirimKanali` |
| Kalıcı hata (403 vb.) | Hemen **Başarısız**, hata mesajı saklanır | `GonderimSonucu.Kalici` |
| 3. denemede de olmadı | **Başarısız**, log'a hata yazılır, panelde "1 başarısız" görünür | `BildirimManager.SonucuIsle` |
| Alıcının konusu yok | **Gönderilmedi** (Atlandı), açıklamasıyla | `BildirimManager` |
| Sunucu gönderim sırasında kapandı | Her gönderimden sonra kaydedildiği için gönderilmiş bildirim tekrar gitmez; gönderilmemiş olan açılışta gider | Giden kutusu (outbox) |
| Adres servisi yanıt vermedi | Bildirim **koordinatla** gider | `IKonumServisi` istisna fırlatmaz |

**Neden giden kutusu (outbox)?** Bildirimi acil buton isteğinin içinde göndermek iki soruna yol açardı. Birincisi, ntfy 10 saniye yanıt vermezse yaşlı 10 saniye boş ekrana bakardı. İkincisi, gönderim başarısız olursa olay kaydedilmiş ama bildirim kaybolmuş olurdu. Bunun yerine bildirim, olayla **aynı transaction'da** "Bekliyor" olarak yazılıyor ve gönderimi arka plan servisi yapıyor. Olay varsa bildirimi de vardır.

## Konum alınamazsa

| Durum | Sonuç |
|---|---|
| Kullanıcı izin vermedi / cihazda konum yok / 5 sn içinde gelmedi | Form **konumsuz** gönderilir; alarm gecikmez |
| Koordinat geçersiz (aralık dışı, `0,0`) ya da sayı değil | Konum atılır, alarm yine açılır (CHECK kısıtı `CK_Olay_Konum` son savunma) |
| İlk basışta konum yoktu, 5 dk içindeki ikinci basışta geldi | Yeni alarm açılmaz, mevcut olaya konum eklenir |
| Konum var ama doğruluk 1 km'den kötü (IP'den tahmin) | Kaydedilir, "(yaklaşık)" yazılır |
| Konum yok | Bildirimde **yaşlının kayıtlı ev adresi** yazılır: yakın yine de nereye gideceğini bilir |

## Gizlilik

- Bildirimde yalnızca ad, saat, konum ve telefon bulunur; **kronik hastalık ve acil durum notu gönderilmez** (ntfy.sh mesajları sunucuda kısa süre saklar).
- Konum yalnızca acil butona basıldığında, tarayıcı izniyle alınır; sürekli takip yok.
- Gerçek kullanımda erişim anahtarlı konu ya da kendi ntfy sunucusu önerilir (`Bildirim:Ntfy:SunucuAdresi`).

## Kendin deneme

1. Telefona ntfy uygulamasını kur, örneğin `yakin-deneme-ab12cd` konusuna abone ol.
2. `selin@ornek.test` ile giriş yap → **Bildirim ayarları** → konuyu kaydet → **Test bildirimi gönder**.
3. `ayse@ornek.test` ile giriş yap (Selin, Ayşe'ye atanmış) → **ACİL YARDIM** → tarayıcı konum izni ister.
4. En geç 10 sn içinde telefona "ACİL: Ayşe Örnekoğlu" bildirimi gelir; dokununca harita açılır. Genel Bakış'ta konum ve "1 gönderildi" görünür.

API'yi uygulamadan bağımsız denemek için:

```bash
curl -d '{"topic":"yakin-deneme-ab12cd","title":"Deneme","message":"merhaba","priority":3}' https://ntfy.sh/
curl -A "YasliBakim/egitim-projesi" "https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=39.92077&lon=32.85411"
```

## Sözlü sınav soruları

**1. Acil bildirimi kime, nasıl gönderiyorsun?**
Yaşlıya atanmış bütün yakınlara (`YasliBakicilar` tablosu). Acil butona basılınca olay ile birlikte her yakın için bir `Bildirim` satırı "Bekliyor" olarak yazılıyor. Arka plan servisi 10 saniyede bir bekleyenleri alıyor ve ntfy REST API'sine `POST` ile JSON gönderiyor (konu, başlık, metin, öncelik 5, haritaya giden bağlantı). Yakının telefonundaki ntfy uygulaması kendi konusuna abone olduğu için bildirimi anında alıyor. Konusu tanımlı olmayan yakına gönderilmiyor ve bu kayıtta "Gönderilmedi" olarak görünüyor.

**2. Konum alınamazsa ne yapıyorsun?**
Alarm hiçbir zaman konumu beklemiyor. Tarayıcıya en fazla 5 saniye tanınıyor (ve 6 saniyelik bir yedek süre var); izin verilmezse ya da hata olursa form konumsuz gönderiliyor. Sunucu geçersiz koordinatı da atıyor. Konum yoksa bildirime yaşlının kayıtlı ev adresi yazılıyor. İkinci basışta konum gelirse mevcut olaya ekleniyor.

**3. API anahtarını nerede sakladın?**
Kodda ve `appsettings.json`'da değil. Geliştirmede `dotnet user-secrets` ile (depo dışında, kullanıcı profilinde), sunucuda `Bildirim__Ntfy__Token` ortam değişkeniyle veriliyor. Uygulama ikisini de aynı yapılandırma anahtarından (`Bildirim:Ntfy:Token`) okuyor. Anahtar varsa `Authorization: Bearer` başlığıyla gönderiliyor (test: `Ntfy_AnahtarVarsaBearerBasligiylaGonderir`).

**4. API çağrısı başarısız olursa ne oluyor?**
Hata geçici ya da kalıcı diye ayrılıyor. Zaman aşımı, ağ hatası, 5xx ve 429 geçici sayılıyor: 30 ve 60 saniye bekleyip en fazla 3 kez deneniyor, 429'da sunucunun `Retry-After` süresine uyuluyor. 400/401/403 kalıcı sayılıyor ve hemen "Başarısız" yapılıyor. Her iki durumda da hata mesajı kayda yazılıyor, log'a düşüyor ve panelde görünüyor. Olay ise her durumda kaydedilmiş oluyor.

**5. Yanıtı nasıl ayrıştırdın?**
`System.Text.Json` ile küçük `record`'lara (`NtfyYaniti(Id)`, `NtfyHatasi(Error)`, `NominatimYaniti(DisplayName, Error)`); yalnızca ihtiyaç duyulan alanlar okunuyor. Önce HTTP durum koduna bakılıyor. Başarılıysa `id` / `display_name`, değilse `error` alanı okunuyor. Gövde JSON değilse (ör. vekil sunucunun HTML hata sayfası) `JsonException` yakalanıyor ve yalnızca HTTP kodu kullanılıyor. Nominatim'in "200 ama `error` alanı var" yanıtı da sonuç yok sayılıyor.

## Teorik kavramlar

- **REST:** kaynak adresleri + HTTP yöntemleri (`GET` okur, `POST` oluşturur) + durum kodları (2xx başarı, 4xx istemci hatası, 5xx sunucu hatası). Burada ntfy'ye `POST`, Nominatim'e `GET` yapılıyor.
- **API kimlik doğrulama:** Bearer token (`Authorization` başlığı); anahtar yapılandırmadan gelir, kodda durmaz. Nominatim anahtarsızdır ama kimlik olarak `User-Agent` ister.
- **Rate limit (hız sınırı):** servisin belirli sürede kabul ettiği istek sayısı. Sunucu tarafı (ntfy 429 + `Retry-After`) ve istemci tarafı (Nominatim için kendi 1 sn kuralımız, tur başına en fazla 20 bildirim) birlikte uygulanıyor.
- **Hata yönetimi:** zaman aşımı, geçici/kalıcı hata ayrımı, katlanarak artan bekleme (exponential backoff), giden kutusu (outbox) ve "en az bir kez" teslim.

## Bilinen sınırlar

- Bildirim yalnızca acil olayda gidiyor; diğer olay türleri için yakın tercihi Hafta 11'de.
- Gönderim en az bir kez (at-least-once) yapılıyor: ntfy'den yanıt gelmeden bağlantı koparsa aynı bildirim iki kez gidebilir.
- Tek kanal (ntfy). SMS/e-posta için `IBildirimKanali`'nın yeni bir uygulaması yazılmalı.
- Nominatim'in 1 istek/sn kuralı tek sunucu içinde uygulanıyor; birden çok sunucu çalışırsa paylaşılan bir sınırlayıcı gerekir.

## Yapay zekâ kullanımı

Ayrıntı: [Yapay Zekâ Kullanım Günlüğü → Hafta 9](YapayZekaGunlugu.md#hafta-9-ayrıntısı).
