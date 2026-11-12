# Ara Sürüm v0.1.0: Entegrasyon ve Demo (Hafta 8)

Hafta 3–7'de geliştirilen modüller uçtan uca birleştirildi. Bu hafta yeni bir modül eklenmedi; modüller arasındaki boşluklar kapatıldı ve çalışan ilk sürüm Git'te **`v0.1.0`** etiketiyle işaretlendi.

> Kullanıcı + veritabanı + çekirdek modüller birlikte çalışıyor: bakıcının girdiği hatırlatma yaşlının panelinde görünüyor. Yaşlının yanıtı, günlük durumu ve acil butonu olay üretiyor. Olay bakıcının panelinde görünüyor ve bakıcı onu "gördüm" ve "çözüldü" diye kapatıyor.

## Mimari özet

```mermaid
flowchart LR
    subgraph Sunum["Sunum: yaslibakimapp (Razor Pages)"]
        G[Hesap/Giris]
        PY[Panelim<br/>yaşlı]
        GB[Genel Bakış /<br/>yakın paneli]
        DT[Yaslilar/Detay]
        HD[Hatirlatmalar/Duzenle]
        AK[Aktiviteler/Yeni, Gecmis]
        BG[[KacirilanHatirlatmaServisi<br/>her dakika]]
    end
    subgraph Is["İş: YasliBakim.Business"]
        KM[KimlikManager]
        HM[HatirlatmaManager]
        TM[HatirlatmaTakipManager]
        AM[AktiviteManager]
        OM[OlayManager]
    end
    subgraph Veri["Veri: YasliBakim.DataAccess (EF Core)"]
        DB[(SQL Server LocalDB<br/>Kullanicilar, Yaslilar, Bakicilar,<br/>YasliBakicilar, Hatirlatmalar,<br/>AktiviteKayitlari, Olaylar)]
    end
    G --> KM
    HD --> HM
    PY --> TM & AM & OM
    AK --> AM
    DT --> TM & AM & HM
    GB --> OM
    BG --> TM
    KM & HM & TM & AM & OM --> DB
```

- **4 katman, tek yönlü bağımlılık:** Sunum → İş → Veri; varlıklar (`YasliBakim.Entities`) hepsinde ortak. Sayfa veritabanına doğrudan erişmez.
- **Ortak altyapı:** kimlik ve rol (çerez + `[Authorize(Roles)]`), sahiplik (`YasliErisimi`), saat (`TimeProvider`) ve DI kayıtları (`Program.cs`).
- **Modüller tablolar üzerinden konuşur, birbirini çağırmaz:** hatırlatma modülü olay tablosuna yazar, yakın paneli olay tablosunu okur. Böylece bir modül değiştiğinde diğerinin kodu değişmez.

## Hangi modül hangi veriyi nereden alıyor?

| Modül / ekran | Okuduğu veri | Yazdığı veri | Kimlik nereden? |
|---|---|---|---|
| Giriş (Hafta 5) | `Kullanicilar` (e-posta, parola hash'i, rol) | Başarısız deneme sayısı, kilit | — |
| Hatırlatma ekleme (Hafta 6) | `Yaslilar`, `YasliBakicilar` (atanmış mı?) | `Hatirlatmalar` (+ `OlusturanBakiciId`) | Bakıcı Id'si oturumdaki `bakici_id` claim'inden |
| Yaşlı paneli (Hafta 6–7) | `Hatirlatmalar` → günlük plan, `AktiviteKayitlari` (onaylar, bugünkü durum) | Onay kaydı, günlük durum, acil olay | Yaşlı Id'si oturumdaki `yasli_id`'den, formdan **asla** |
| Kaçırılan hatırlatma servisi (Hafta 6) | Aktif hatırlatmalar + dün/bugün onayları | `Kacirildi` kaydı + `Olaylar` | Sistem (arka plan) |
| Günlük durum / aktivite (Hafta 7) | `AktiviteKayitlari` | Durum/aktivite kaydı, kötü günde `Olaylar` (Anomali) | Oturum + `HedefYasliAsync` |
| **Yakın paneli (Hafta 8)** | `Olaylar` (yalnızca atanmış yaşlılarınki), `Yaslilar`, bugünkü hatırlatmalar | Olay durumu: Görüldü / Çözüldü, `IlgilenenBakiciId`, `CozulmeZamani` | Bakıcı Id'si oturumdan |
| Yaşlı detayı | Hatırlatmalar, bugünkü plan, 7 günlük uyum ve gün özeti | Hatırlatma pasif/aktif | Sahiplik: `YasliyaErisebilirMiAsync` |

**Tek veri, çok ekran:** Hasan'ın "Atla" dediği ilaç aynı `AktiviteKaydi` satırından üç yerde görünür: Panelim'de "Atlandı" rozeti, Detay'da uyum özeti, Genel Bakış'ta olay.

## Bu hafta yapılan entegrasyon ve düzeltmeler

| # | Sorun (entegrasyonda ortaya çıktı) | Etkisi | Çözüm |
|---|---|---|---|
| 1 | Hatırlatma, günlük durum ve acil buton olay üretiyordu ama **olayı kapatan bir ekran yoktu**. `GorulduIsaretleAsync` hiçbir sayfadan çağrılmıyordu | Açık olay listesi sürekli büyüyor, bakıcı "kim ilgileniyor?" bilgisini giremiyor; zincir yarıda kalıyordu | Genel Bakış'a **Gördüm** / **Çözüldü** butonları eklendi. "Gördüm" ilgilenen bakıcıyı yazar, "Çözüldü" olayı listeden kaldırır |
| 2 | `OlayManager` bakıcının o yaşlıya atanıp atanmadığını **kontrol etmiyordu** | Form ya da adres değiştirilerek başka yaşlının olayı kapatılabilirdi (IDOR) | Servis artık `YasliBakicilar` tablosuna bakıyor (`UnauthorizedAccessException` → Erişim engellendi). Yönetici yalnızca görüntüler |
| 3 | `OlayManager` saati doğrudan `DateTime.Now` ile alıyordu; diğer servisler `TimeProvider` kullanıyor | Olay zamanı ile hatırlatma/aktivite zamanları farklı saatten gelebilir, test edilemez | `TimeProvider` enjekte edildi; acil olayın zamanı ve çözülme zamanı aynı saatten gelir |
| 4 | Acil butona art arda basmak her seferinde **yeni kritik alarm** açıyordu | Yaşlılarda çift basma sık; yakınlar aynı olay için 2–3 alarm görüyordu | Son **5 dakikada** açık bir acil olay varsa yenisi açılmaz, mevcut olay döner. Çözüldükten sonra basılırsa yeni olay açılır |
| 5 | Olay tablosunda tür, seviye ve durum kod adıyla görünüyordu (`KacirilanHatirlatma`, `Acik`) | Okunması zor | Enum'lara `[Display]` eklendi ("Kaçırılan hatırlatma", "Açık"); seviye renkli rozet (metinle birlikte) |
| 6 | Sürüm bilgisi yoktu | Demo veya hata bildiriminde hangi sürüm olduğu bilinmiyordu | `Directory.Build.props` → `0.1.0`, sayfa altında "Sürüm 0.1.0", Git etiketi `v0.1.0` |

## Test yaklaşımı (entegrasyon testi)

| Seviye | Ne test edilir | Örnek | Araç |
|---|---|---|---|
| Birim | Tek kural, saf sınıf | `HatirlatmaKurallari`, `AktiviteKurallari`, `OlayTestleri` | xUnit + `SabitSaat` |
| Servis + veritabanı | Servis ve gerçek şema (FK, CHECK) | `CrudTestleri`, `AktiviteTestleri` | Bellekte SQLite |
| Sayfa (HTTP) | Giriş, rol, sahiplik, form | `YetkiTestleri`, `*SayfaTestleri` | `WebApplicationFactory` |
| **Uçtan uca** | Birden çok modül, demo sırasıyla | `UctanUcaTestleri.DemoSenaryosu_...` | `WebApplicationFactory` + örnek veri |

- Uçtan uca test **demo senaryosunun kendisidir**: bakıcı hatırlatma ekler → yaşlı panelde görür, atlar → durum bildirir → acile iki kez basar → bakıcı üç olayı görür, kapatır → detay ve geçmiş aynı veriyi gösterir. Bir modülün çıktısı diğerinin girdisi olduğu için zincirin herhangi bir halkası bozulursa test kırılır.
- **Regresyon:** her değişiklikten sonra bütün testler (`dotnet test`) çalıştırılır. 116 → **126** test, hepsi geçiyor. Eski bir testin kırılması, yeni kodun eski bir davranışı bozduğunu gösterir. Örneğin `CozulduIsaretleAsync` imzası değişince eski CRUD testi derlenmedi ve güncellendi.
- Testler SQLite'ta çalışır. Ayrıca uygulama SQL Server LocalDB'de çalıştırılıp aynı akış elle (ve `curl` ile) denendi.

## Demo senaryosu (yaklaşık 5 dakika)

Hazırlık: `dotnet run --project yaslibakimapp`, tarayıcıda `http://localhost:5197`. İki pencere açın: biri normal, biri gizli pencere (iki ayrı oturum). Parola hepsinde `Demo1234`.

| Adım | Kim | Ne yapılır | Ne gösterilir / söylenir |
|---|---|---|---|
| 1 | — | Giriş sayfası, alttaki "Sürüm 0.1.0" | Etiketli ara sürüm; giriş zorunlu, roller var |
| 2 | **Murat** (bakıcı) `murat@ornek.test` | Genel Bakış | Yalnızca kendisine atanmış yaşlılar (Mehmet, Hasan) ve onların açık olayları |
| 3 | Murat | Hasan → Detay → "+ Yeni hatırlatma": *"Demo ilacı"*, tür İlaç, saat = **şu anki saat**, günlük | Hatırlatma modülü; form doğrulaması; kayıt `OlusturanBakiciId` ile |
| 4 | **Hasan** (yaşlı) `hasan@ornek.test`, gizli pencere | Panelim | Yeni ilaç "Bugün" listesinde, büyük **Yaptım / Atla** butonları |
| 5 | Hasan | "Demo ilacı" → **Atla** | Onay kaydı "Atlandı"; ilaç olduğu için yakınlara olay oluşur |
| 6 | Hasan | "Bugün nasılsınız?" → **Çok kötü**, ağrı 9, not "Başım dönüyor" | Günlük durum modülü; kötü gün → Anomali (Yüksek) |
| 7 | Hasan | **ACİL YARDIM** butonuna iki kez basın | Tek kritik olay (çift basma alarm çoğaltmaz) |
| 8 | Murat | Genel Bakış'ı yenileyin | En üstte **Kritik / Acil buton**, altında Anomali ve Kaçırılan hatırlatma; hepsi Türkçe |
| 9 | Murat | Acil olayda **Gördüm**, sonra üçünde de **Çözüldü** | İlgilenen: Murat Hemşireoğlu; olaylar listeden kalkar |
| 10 | Murat | Hasan → Detay | Bugünkü durum "Çok kötü / Başım dönüyor", uyum özetinde atlanan doz |
| 11 | **Selin** `selin@ornek.test` | Adres çubuğuna `/Yaslilar/Detay/<Hasan'ın Id'si>` | **Erişim engellendi**: Selin Hasan'a atanmamış (sahiplik/IDOR koruması) |
| 12 | **Yönetici** `yonetici@ornek.test` | Genel Bakış | Tüm olayları görür ama işaretleme butonu yoktur (yalnızca izler) |

Yedek: canlı demo aksarsa `dotnet test --filter UctanUcaTestleri` aynı senaryoyu otomatik olarak çalıştırır.

## Sözlü sınav soruları

**1. Şu ana kadarki mimarini özetle.**
Katmanlı mimari kullanıyorum ve her katman ayrı bir C# projesi. Sunum katmanı ASP.NET Core Razor Pages; sayfalar yalnızca servis arayüzlerini (`IHatirlatmaService` vb.) çağırıyor. İş katmanı kuralları tutuyor: zaman pencereleri, günde bir durum, sahiplik, alarm üretimi. Saf kural sınıfları (`HatirlatmaKurallari`, `AktiviteKurallari`) ayrı, böylece hem servis hem sayfa aynı kuralı kullanıyor. Veri katmanı EF Core ile repository'ler ve `YasliBakimDbContext`; kısıtlar (FK, CHECK, UNIQUE) veritabanında da var. Varlıklar ortak projede. Bağımlılıklar `Program.cs`'te DI ile veriliyor, saat bile (`TimeProvider`). Bu yüzden testlerde gerçek veritabanı yerine SQLite, gerçek saat yerine sabit saat kullanabiliyorum. Kimlik çerezle tutuluyor, roller Yönetici / Bakıcı / Yaşlı, sahiplik `YasliErisimi` ile kontrol ediliyor.

**2. Hangi modül hangi veriyi nereden alıyor?**
Yukarıdaki tablo. Özetle: modüller birbirini doğrudan çağırmıyor, ortak tablolar üzerinden haberleşiyor. Hatırlatma modülü `Hatirlatmalar`'a yazıyor. Yaşlının yanıtı ve günlük durumu `AktiviteKayitlari`'na yazılıyor. Bir sorun varsa (atlanan ilaç, kötü gün, acil buton) `Olaylar` tablosuna satır ekleniyor. Yakın paneli ise yalnızca `Olaylar`'ı, o bakıcıya atanmış yaşlılar için okuyor. Kimlik bilgisi (hangi yaşlı, hangi bakıcı) hiçbir zaman formdan değil, oturum çerezindeki claim'lerden geliyor.

**3. En çok zorlandığın entegrasyon neydi, nasıl çözdün?**
Olay zinciri. Üç ayrı modül (hatırlatma, günlük durum, acil buton) olay üretiyordu ve her biri kendi testinde doğru çalışıyordu. Ama uçtan uca senaryoyu yazınca olayın **kapatılamadığını** gördüm: servisteki `GorulduIsaretleAsync` hiçbir sayfadan çağrılmıyordu, sahiplik kontrolü yoktu ve saat diğer modüllerden farklı kaynaktan (`DateTime.Now`) geliyordu. Modüller tek başına doğru ama birlikte eksikti. Çözüm: `OlayManager`'a `TimeProvider` ve bakıcı-yaşlı atama kontrolü ekledim, Genel Bakış'a Gördüm/Çözüldü butonları koydum ve senaryonun tamamını `UctanUcaTestleri` ile otomatik test ettim. Senaryoyu elle denerken acil butona iki kez basınca iki alarm oluştuğunu da gördüm; 5 dakikalık tekrar kuralı ekledim.

**4. Yapay zekâdan aldığın bir kod parçasını satır satır açıkla.**
`OlayManager.AcilButonAsync` ([kaynak](../YasliBakim.Business/Concrete/OlayManager.cs)):

```csharp
public async Task<Olay> AcilButonAsync(int yasliId, string? aciklama = null)
{
    var simdi = Simdi;                                   // (1)
    var sinir = simdi - AcilTekrarSuresi;                // (2)
    var acikAcil = (await _repository.GetAllAsync(o => o.YasliId == yasliId && o.Tur == OlayTuru.AcilButon
            && o.Durum != OlayDurumu.Cozuldu && o.OlusmaZamani >= sinir))   // (3)
        .MaxBy(o => o.OlusmaZamani);                     // (4)
    if (acikAcil is not null)
        return acikAcil;                                 // (5)

    var olay = new Olay { YasliId = yasliId, Tur = OlayTuru.AcilButon, Seviye = OlaySeviyesi.Kritik,
        Aciklama = aciklama ?? "Acil butona basıldı.", OlusmaZamani = simdi };   // (6)
    await _repository.AddAsync(olay);                    // (7)
    await _repository.SaveAsync();                       // (8)
    return olay;
}
```

1. Şu anki zaman `TimeProvider`'dan alınır. Testte `SabitSaat` verilir, böylece "4 dakika sonra tekrar bastı" gibi durumlar beklemeden test edilir. Tek bir değişkende tutulur ki iki satırda iki farklı "şimdi" olmasın.
2. Pencerenin başlangıcı: şimdiden 5 dakika (`AcilTekrarSuresi`) önce.
3. Bu yaşlının, **çözülmemiş**, **acil buton** türündeki ve son 5 dakikada açılmış olaylarını getirir. Lambda EF Core tarafından SQL `WHERE`'e çevrilir; filtre veritabanında çalışır.
4. Birden fazla varsa en yenisi alınır (`MaxBy`). Normalde zaten en fazla bir tane olur.
5. Varsa **yeni olay açılmaz**, mevcut olay döner: yakınlar zaten uyarıldı. Panel yine "Yakınlarınıza haber verildi" der, yani yaşlı için davranış değişmez.
6. Yoksa yeni olay: seviye her zaman **Kritik**, açıklama verilmemişse varsayılan metin (`??`). Zaman (1)'deki değer, entity'nin varsayılanı (`DateTime.Now`) değil.
7. EF Core'a "eklenecek" olarak bildirilir. Henüz veritabanına gitmez.
8. `SaveChanges` tek bir `INSERT` gönderir; `olay.Id` bu satırdan sonra dolar.

Neden çözülmüş olay sayılmıyor? Bakıcı "çözüldü" dedikten sonra yaşlı tekrar basarsa bu **yeni** bir acil durumdur ve yeni alarm gerekir (`AcilButon_BesDakikaSonraVeyaCozulduktenSonraYeniOlayAcar` testi).

**5. Bir sonraki aşamanın planı nedir?**
[İlerleme raporu → Sonraki aşama](IlerlemeRaporu.md#sonraki-aşama-hafta-9).

## Teorik kavramlar

- **Entegrasyon:** ayrı geliştirilen modüllerin birlikte çalışır hâle getirilmesi. Burada modüller ortak tablolar ve ortak altyapı (kimlik, sahiplik, saat) üzerinden birleşiyor. Entegrasyon hataları modülün içinde değil **sınırında** çıkar: üretilen ama tüketilmeyen olay, farklı saat kaynağı, eksik yetki kontrolü.
- **Sürümleme (Semantic Versioning):** `MAJOR.MINOR.PATCH`. Geriye uyumsuz değişiklik MAJOR'ı, yeni özellik MINOR'ı, hata düzeltmesi PATCH'i artırır. `0.x` "ilk geliştirme" demektir; veri modeli ve arayüz henüz kararlı değil. Bu yüzden ilk ara sürüm `0.1.0`. Sürüm kodda (`Directory.Build.props`), Git'te (`v0.1.0` etiketi) ve [CHANGELOG](../CHANGELOG.md)'da aynıdır.
- **Regresyon:** yeni bir değişikliğin daha önce çalışan bir şeyi bozması. Önlemi: her değişiklikten sonra bütün test paketini çalıştırmak. Bu haftaki imza değişikliği eski bir testi kırdı ve hemen fark edildi.

## Bilinen sınırlar

- Örnek veride bugünden önceki hatırlatmalar uygulama her açıldığında "kaçırıldı" olarak işaretlendiği için bakıcı panelinde çok sayıda açık olay birikir (Murat'ta ~35). Demodan önce eski olayları "Çözüldü" ile kapatmak ya da veritabanını sıfırlamak gerekir. Toplu kapatma ve olay filtresi sonraki haftaya.
- Olay bildirimi yalnızca uygulama içindedir; sayfa kendiliğinden yenilenmez (SMS/e-posta/anlık bildirim yok).
- Önceki haftalardan devreden sınırlar ilgili dokümanlarda: [Güvenlik](Guvenlik.md#bilinen-sınırlar--sonraki-adımlar), [Hatırlatma](Hatirlatma.md#bilinen-sınırlar), [Günlük durum](GunlukDurum.md#bilinen-sınırlar).

## Yapay zekâ kullanımı

Bu haftaki kullanım ve tüm haftaların özeti: [Yapay Zekâ Kullanım Günlüğü](YapayZekaGunlugu.md).
