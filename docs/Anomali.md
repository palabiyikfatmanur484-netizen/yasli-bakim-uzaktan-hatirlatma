# Anomali Modülü: Kural Tabanlı Uyarılar (Hafta 10)

> Aynı haftanın yapay zekâ bileşeni (son 7 günün önceki 7 günle karşılaştırılması, Claude API, çıktı doğrulama) ayrı dokümanda: [YapayZekaBileseni.md](YapayZekaBileseni.md).


Önceki haftalarda olaylar yalnızca **bir şey olduğunda** açılıyordu: acil buton, atlanan veya kaçırılan doz, kötü gün bildirimi. Bu modülde üç ekleme var:

1. **Bir şey olmadığında da** olay açılıyor: yaşlıdan uzun süre hiçbir kayıt gelmezse (*uzun sessizlik*).
2. **Tekrar eden sorun** daha ciddi sayılıyor: art arda alınmayan ilaç dozlarında seviye *Kritik*'e yükseliyor.
3. Bakıcı biriken olaylarla başa çıkabiliyor: Genel Bakış'ta **filtre** ve **toplu kapatma** var.

## Dosyalar

| Katman | Dosya | Görev |
|---|---|---|
| Veri modeli | [OlayTuru.cs](../YasliBakim.Entities/Enums/OlayTuru.cs) | Yeni tür: `Sessizlik = 4` ("Uzun sessizlik") |
| İş kuralları | [AnomaliKurallari.cs](../YasliBakim.Business/Kurallar/AnomaliKurallari.cs) | Sessizlik süresi, gündüz saatleri, yaşam belirtisi tanımı, art arda eşiği, toplu kapatma sınırı |
| Servis | [AnomaliManager.cs](../YasliBakim.Business/Concrete/AnomaliManager.cs) | `SessizlikleriIsleAsync`: sessiz yaşlılar için olay açar |
| Servis | [HatirlatmaTakipManager.cs](../YasliBakim.Business/Concrete/HatirlatmaTakipManager.cs) | Alarm seviyesi: art arda 3. alınmayan ilaç dozu → Kritik |
| Servis | [OlayManager.cs](../YasliBakim.Business/Concrete/OlayManager.cs) | `TopluCozAsync`, filtreli `AcikOlaylarAsync` |
| Veri erişim | [EfOlayRepository.cs](../YasliBakim.DataAccess/Concrete/EfOlayRepository.cs), [EfAktiviteKaydiRepository.cs](../YasliBakim.DataAccess/Concrete/EfAktiviteKaydiRepository.cs) | Filtreli olay sorgusu, yaşlı başına son yaşam belirtisi ve son sessizlik olayı (veritabanında `GROUP BY`) |
| Arka plan | [SessizlikKontrolServisi.cs](../yaslibakimapp/Servisler/SessizlikKontrolServisi.cs) | 10 dakikada bir `SessizlikleriIsleAsync` çağırır |
| Sayfa | [Index (Genel Bakış)](../yaslibakimapp/Pages/Index.cshtml) | Filtre formu, seçim kutuları, "Seçilenleri çözüldü işaretle" |
| Test | [AnomaliTestleri](../YasliBakim.Tests/AnomaliTestleri.cs), [OlayTestleri](../YasliBakim.Tests/OlayTestleri.cs), [OlaySayfaTestleri](../YasliBakim.Tests/OlaySayfaTestleri.cs), [UctanUcaTestleri](../YasliBakim.Tests/UctanUcaTestleri.cs) | 26 yeni test (toplam 152) |

**Migration yok.** `Olaylar.Tur` sütunu `int` ve üzerinde CHECK kısıtı yok; yeni enum değeri şema değişikliği gerektirmiyor. Bu, `dotnet ef migrations has-pending-model-changes` ile kontrol edildi.

## 1. Uzun sessizlik

```
son yaşam belirtisi ─────────── 12 saat ───────────▶ gündüz (09:00–21:00) ise → "Uzun sessizlik" (Yüksek)
```

| Kural | Değer / tanım | Neden |
|---|---|---|
| Sessizlik süresi | **12 saat** | Günde 2–3 doz ilacı olan biri 12 saatte en az bir kez yanıt verir. Daha kısa süre gece uykusunu alarm sayar. |
| Yalnızca **gündüz** (09:00–21:00) uyarı | `AnomaliKurallari.GunduzMu` | Akşam 20:00'den beri ses yoksa uyarı sabah 08:00'de değil 09:00'da gelir. Yakınlar gece uyandırılmaz. |
| **Yaşam belirtisi** sayılanlar | Yaptım / Atla yanıtı, günlük durum, aktivite (bakıcının girdiği dahil), **giriş** | Yaşlının bir şey yaptığını ya da biriyle temas ettiğini gösterir. |
| Sayılmayan | Sistemin yazdığı **"Kaçırıldı"** kaydı | Bu kayıt tam tersine yaşlının yanıt **vermediği** için oluşur. |
| Hangi yaşlılar | Yalnızca **aktif hesabı olan** yaşlılar | Hesabı olmayan ya da kapatılmış yaşlı kayıt bırakamaz, sürekli "sessiz" görünürdü. |
| Hiç kaydı yoksa | Sessizlik hesabın açıldığı andan sayılır | Yeni hesap açıldı ama hiç kullanılmıyorsa bu da bildirilmeli. |
| Bir sessizlik dönemi = **bir olay** | Son belirtiden sonra açılmış bir sessizlik olayı varsa yenisi açılmaz. Bakıcı olayı kapatmış olsa da açılmaz. | Kontrol 10 dakikada bir çalışıyor. Bu kural olmasa aynı sessizlik için günde onlarca alarm çıkardı (alarm yorgunluğu). |
| Dönem ne zaman kapanır | Yaşlı yeni bir kayıt bırakınca (ya da giriş yapınca) | Sonraki uzun sessizlik yeni bir olaydır. |

**Neden arka plan servisi?** Sessizlik bir *eylem* değil, eylemin *yokluğu*. Bunu tetikleyecek bir istek yok, ancak periyodik bir kontrolle fark edilebilir. Hafta 6'daki `KacirilanHatirlatmaServisi` ile aynı yapı kullanıldı: zamanlayıcı sunum katmanında, iş mantığı `AnomaliManager`'da. Böylece mantık arka plan servisi olmadan, sabit bir saatle test edilebiliyor. Kontrol 10 dakikada bir yapılıyor, çünkü eşik saatlerle ölçülüyor ve dakikalık kontrol gereksiz yük olurdu.

**Sorgu:** her turda yalnızca iki gruplu sorgu çalışıyor: "yaşlı başına son yaşam belirtisi" (`IX_AktiviteKaydi_Yasli_Zaman`) ve "yaşlı başına son sessizlik olayı" (`IX_Olay_Yasli_Zaman`). Yaşlı sayısı artsa da her turdaki sorgu sayısı sabit kalıyor.

## 2. Seviye yükseltme (art arda alınmayan ilaç)

| Durum | Seviye |
|---|---|
| Kaçırılan / atlanan **randevu** | Orta (değişmedi) |
| Kaçırılan / atlanan **ilaç** dozu | Yüksek (değişmedi) |
| **Art arda 3.** alınmayan ilaç dozu | **Kritik** + açıklamaya "Art arda 3. alınmayan ilaç dozu." |

- **"Alınmayan"** = *Atlandı* veya *Kaçırıldı*. Arada alınan bir doz (*Tamamlandı* ya da *Gecikti*) sayımı sıfırlar.
- **Bütün ilaçlar birlikte sayılır.** Sabah tansiyon, öğle şeker ve akşam tansiyon ilacı alınmadıysa bu üç dozdur. Sorun tek bir ilaçta değil, yaşlının durumunda olabilir.
- Geriye en fazla **3 gün** bakılır; daha eski kayıtlar sayıma girmez.
- **Aynı turda işlenen dozlar da sayılır.** Uygulama bir gece kapalı kaldıysa, açılışta dünün üç dozu birlikte "kaçırıldı" yapılır. Dozlar eskiden yeniye işlenir ve henüz kaydedilmemiş olanlar da sayıma eklenir. Böylece üçüncüsü Kritik olur (test: `ArtArdaUcuncuKacirilanIlac_AyniTurdaIslenseBileKritikOlur`).

**Neden?** Tek bir unutulan doz tesadüf olabilir. Üst üste alınmayan dozlar ise yaşlının ilacı bıraktığını, ilacının bittiğini ya da kendini kötü hissettiğini gösterir. Kritik seviye listede en üste çıkar ve acil butonla aynı renkte görünür.

## 3. Filtre ve toplu kapatma (Genel Bakış)

- **Filtre:** yaşlı, tür ve en az seviye. Filtre bir **GET** formu, değerler adres çubuğuna yazılıyor (`/?FiltreTur=Sessizlik`). Filtreli liste yer imine eklenebiliyor ve sayfa yenilenince korunuyor. Gördüm/Çözüldü/toplu işlemden sonra da aynı filtreye geri dönülüyor.
- **Filtre sunucuda, sahiplik filtresinin üstüne ekleniyor.** Bakıcı adres çubuğuna kendisine atanmamış bir yaşlının Id'sini yazarsa liste boş geliyor. Geçersiz bir değer (`FiltreTur=99`) filtre yok sayılarak işleniyor, sayfa çökmüyor.
- **Toplu kapatma:** her satırda bir seçim kutusu ve başlıkta "tümünü seç" var. Satırlarda zaten Gördüm/Çözüldü formları olduğu ve form içinde form olamayacağı için kutular `form="toplu-form"` özniteliğiyle alttaki forma bağlanıyor. Gönderimden önce onay soruluyor.

| Toplu kapatma kuralı | Neden |
|---|---|
| **Ya hepsi ya hiçbiri:** seçilenlerden biri bile bakıcıya atanmamış bir yaşlıya aitse hiçbiri kapatılmaz, *Erişim engellendi* döner | Formdaki Id listesine başkasının olayı eklenerek kapatılamaz (IDOR). Kısmen yapılmış işlem kafa karıştırır. |
| Zaten çözülmüş olay hata sayılmaz, **atlanır**; çözülme zamanı değişmez | İki yakın aynı listeye bakıyor olabilir; biri az önce kapatmıştır. |
| Tek seferde en fazla **200** olay; boş liste reddedilir | İstek boyutu sınırlı kalır. |
| Hepsi tek `SaveChanges` ile yazılır | Tek transaction: yarıda kalırsa hiçbiri değişmez. |
| Yönetici toplu kapatma yapamaz (kutular görünmez, form gönderse de reddedilir) | Hafta 7–8 ilkesi: olayla yalnızca atanmış bakıcı ilgilenir, yönetici görüntüler. |

Toplu kapatma, Hafta 8'deki bilinen sınırı da çözüyor: örnek veride biriken eski "kaçırıldı" olayları artık `Tür = Kaçırılan hatırlatma` filtresi + "tümünü seç" ile tek seferde kapatılabiliyor.

## Diğer modüllerle entegrasyon

| Modül | Bağlantı |
|---|---|
| Kimlik (Hafta 5) | Sessizlikte giriş zamanı (`SonGirisZamani`) yaşam belirtisi sayılıyor, pasif hesaplar dışarıda kalıyor. Toplu kapatmada bakıcı kimliği oturumdan geliyor. |
| Hatırlatma (Hafta 6) | Seviye yükseltme mevcut alarm metodunun (`AlarmEkleAsync`) içinde; yanıt ve kaçırma akışları değişmedi. Sistemin "Kaçırıldı" kaydı sessizlikte yaşam belirtisi sayılmıyor. |
| Günlük durum ve aktivite (Hafta 7) | Durum bildirimi ve aktivite kaydı sessizliği bitiriyor. |
| Olay yaşam döngüsü (Hafta 8) | Sessizlik olayları da Gördüm/Çözüldü ile yönetiliyor; toplu kapatma aynı sahiplik kuralını ve aynı çözülme zamanı kuralını (`CK_Olay_CozulmeZamani`) kullanıyor. |
| Uçtan uca senaryo | `Hafta10_SessizlikKontroluOlayAcar_BakiciFiltreleyipTopluKapatir`: kontrol → olay → filtreli liste → toplu kapatma. |

## Demo (yaklaşık 2 dakika)

1. `murat@ornek.test` ile giriş → Genel Bakış. Açık olay sayısı yüksek (örnek veri gürültüsü).
2. **Tür = Kaçırılan hatırlatma** → Filtrele. Adres çubuğunda `?FiltreTur=KacirilanHatirlatma` görünür. Kritik rozetli satırlarda "Art arda 3. alınmayan ilaç dozu" yazar.
3. Başlıktaki kutuyla tümünü seç → **Seçilenleri çözüldü işaretle** → onay. "N olay çözüldü" mesajı çıkar ve sayfa aynı filtrede kalır.
4. **En az seviye = Kritik** ile yalnızca acil ve yükseltilmiş olaylar görünür.
5. Sessizlik: uygulama gündüz açıkken, 12 saattir kaydı olmayan bir yaşlı için en geç 10 dakika içinde "Uzun sessizlik" olayı açılır. Hemen göstermek için `UctanUcaTestleri`'ndeki Hafta 10 testi çalıştırılabilir: `dotnet test --filter Hafta10`.

## Sözlü sınav soruları

**1. Sessizliği nasıl tespit ediyorsun?**
Arka planda 10 dakikada bir çalışan `SessizlikKontrolServisi`, `AnomaliManager.SessizlikleriIsleAsync`'i çağırıyor. Bu metot aktif hesabı olan her yaşlı için son yaşam belirtisini buluyor. Yaşam belirtisi son kaydın zamanı ya da son giriş zamanı; sistemin yazdığı "Kaçırıldı" kayıtları sayılmıyor. 12 saatten eskiyse ve saat 09:00–21:00 arasındaysa "Uzun sessizlik" olayı açılıyor. Aynı sessizlik için ikinci olay açılmasın diye, son belirtiden sonra açılmış bir sessizlik olayı olup olmadığına bakılıyor.

**2. Neden 10 dakikada bir sürekli alarm üretmiyor?**
"Bir sessizlik dönemi = bir olay" kuralı yüzünden. Olayın oluşma zamanı son yaşam belirtisinden yeniyse bu dönem zaten bildirilmiş demektir; bakıcı olayı kapatmış olsa bile yenisi açılmaz. Yaşlı yeniden bir şey yapınca dönem kapanır.

**3. Art arda kaçırılan doz nasıl sayılıyor?**
Yeni alarm eklenirken yaşlının son 3 gündeki ilaç onayları planlanan zamana göre yeniden eskiye sıralanıyor ve baştan itibaren kaç tanesinin "Atlandı/Kaçırıldı" olduğu sayılıyor. İlk alınan doz sayımı kesiyor. Saf bir fonksiyon (`AnomaliKurallari.ArdisikAlinmayanSayisi`) bunu yapıyor. Aynı turda işlenen ama henüz kaydedilmemiş dozlar da listeye ekleniyor; yoksa uygulama kapalı kaldığında üç doz birlikte işlenince hiçbiri Kritik olmazdı.

**4. Toplu kapatmada güvenliği nasıl sağladın?**
Bakıcı kimliği formdan değil oturumdan alınıyor. Servis, seçilen olayların hepsinin bu bakıcıya atanmış yaşlılara ait olduğunu tek tek kontrol ediyor. Biri bile değilse işlemin tamamı reddediliyor ve hiçbir şey değişmiyor. Bu, Hafta 8'deki tekil Çözüldü işlemindeki sahiplik (IDOR) kontrolünün toplu hâli. Testi: `TopluKapatma_ListeyeBaskasininOlayiEklenirseHicbiriKapanmaz`.

## Teorik kavramlar

- **Anomali tespiti (kural tabanlı):** normal davranıştan sapmayı eşiklerle tanımlamak (12 saat, 3 doz). Basit, açıklanabilir ve test edilebilir; dezavantajı kişiye göre uyarlanmaması.
- **Alarm yorgunluğu:** çok sık ya da gereksiz uyarı, önemli uyarının da görmezden gelinmesine yol açar. Önlemler: gece uyarı yok, dönem başına tek olay, seviye yükseltme ile önceliklendirme, toplu kapatma.
- **Atomiklik (ya hepsi ya hiçbiri):** toplu kapatma önce bütün yetkileri kontrol ediyor, sonra tek `SaveChanges` (tek transaction) ile yazıyor.

## Bilinen sınırlar

- Eşikler herkes için aynı (12 saat, 09:00–21:00, 3 doz). Kişiye göre ayar (ör. geç uyuyan biri) yok.
- Sessizlik kontrolü yalnızca uygulama açıkken çalışıyor; sunucu kapalıyken geçen süre açılınca ilk turda bildiriliyor.
- Bildirim hâlâ yalnızca uygulama içinde (SMS/e-posta/anlık bildirim yok) ve sayfa kendiliğinden yenilenmiyor.
- Saat dilimi sunucunun yerel saati; yaşlı başka bir saat diliminde ise "gündüz" yanlış hesaplanır.

## Yapay zekâ kullanımı

Ayrıntı: [Yapay Zekâ Kullanım Günlüğü → Hafta 10](YapayZekaGunlugu.md#hafta-10-ayrıntısı).
