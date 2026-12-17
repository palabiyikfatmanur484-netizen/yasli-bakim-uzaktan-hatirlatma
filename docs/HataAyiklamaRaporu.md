# Hata Ayıklama Raporu: Bildirim geçmişinde çok büyük sayfa numarası (Hafta 13)

Bu belge bir hatanın baştan sona nasıl ayıklandığını adım adım anlatır. Seçilen hata öğretici, çünkü **test geçtiği hâlde üretimde patlıyordu**: test ortamı (SQLite) ile gerçek veritabanı (SQL Server) aynı hatalı girdiye farklı davranıyordu.

| | |
|---|---|
| Etkilenen yer | `/Bildirimler?Sayfa=…` (Hafta 12, `RaporManager.BildirimGecmisiAsync`) |
| Belirti | `Sayfa=2147483647` → **HTTP 500** (yalnızca SQL Server'da) |
| Kök neden | `(sayfa − 1) × 50` `int` aritmetiğinde taşıyıp **−100** oluyor → `OFFSET -100` |
| Neden testte görünmedi | SQLite negatif `OFFSET`'i sessizce 0 sayıyor; SQL Server reddediyor |
| Ek bulgu | Sayfadaki geniş `catch (ArgumentException)` başka bir iç hatayı "doğrulama mesajı" gibi kullanıcıya gösteriyordu |
| Düzeltme | Sayfa numarası `[1, int.MaxValue / 50]` aralığına sıkıştırıldı; depo negatif atlamayı reddediyor; `catch` daraltıldı |
| Regresyon testleri | 3 servis durumu, 1 depo testi, 5 sayfa durumu (büyük, negatif, sıfır, sayı olmayan sayfa numarası; son sayfanın gösterilmesi) |

## 1. Belirti: nasıl fark edildi?

Hafta 13'te kod kapsamına baktıktan sonra "kullanıcının kontrol ettiği her sayı için uç değer" listesi çıkarıldı: sayfa numarası, tarih, kimlik, dönem. Hafta 12'de yazılan sayfalama kodu şöyleydi:

```csharp
sayfa = Math.Max(1, sayfa);
var (kayitlar, toplam) = await _bildirimRepository.GetGecmisAsync(sorgu, atanmis, (sayfa - 1) * SayfaBoyutu, SayfaBoyutu);
```

Alt sınır vardı (`Math.Max`), üst sınır yoktu. Şüphe: `(sayfa − 1) × 50` taşar mı?

## 2. Yeniden üretme: önce testte

Uç değer testi yazıldı (`SinirVeHataSayfaTestleri.UcDegerler_SunucuHatasiVermez`):

```csharp
[InlineData("/Bildirimler?Sayfa=2147483647")]   // int.MaxValue
...
Assert.True((int)yanit.StatusCode < 500);
```

**Sonuç: test GEÇTİ.** Bu noktada iki ihtimal vardı: ya taşma yok ya da test ortamı hatayı göstermiyor.

## 3. Hipotez: taşma gerçekten oluyor mu?

C#'ta `int` çarpımı varsayılan olarak `unchecked`: taşınca hata vermez, sarmalanır (wrap-around).

```
(2 147 483 647 − 1) × 50 = 107 374 182 300
107 374 182 300 mod 2³² = 107 374 182 300 − 25 × 4 294 967 296 = −100   (işaretli 32 bit)
```

Yani sorguya `Skip(-100)` gidiyor. EF Core bunu `OFFSET -100 ROWS` olarak çeviriyor. Test neden geçti? Testler bellekte **SQLite** kullanıyor ve SQLite negatif `OFFSET`'i 0 sayıyor. Üstelik kod, sayfa sayısından büyük bir sayfa istendiğinde son sayfayı yeniden sorguluyordu. İlk sorgu "yanlış ama hatasız" dönünce sonuç doğru göründü.

## 4. Gerçek ortamda doğrulama

Uygulama LocalDB (SQL Server) ile çalıştırıldı, yönetici olarak istek atıldı:

```
/Bildirimler?Sayfa=2          200
/Bildirimler?Sayfa=2147483647 500
/Bildirimler?Sayfa=42949673   200    ← (42 949 672 × 50 = 2 147 483 600, hâlâ sığıyor)
```

Uygulama günlüğü:

```
fail: Microsoft.EntityFrameworkCore.Query[10100]
      Microsoft.Data.SqlClient.SqlException (0x80131904): The offset specified in a OFFSET clause may not be negative.
```

Hipotez doğrulandı. Taşma sınırı da hesapla uyumlu: `int.MaxValue / 50 = 42 949 672`. Bu sayfa çalışıyor, ondan sonra gelen ilk sayfalar taşıyor.

## 5. Testin hatayı göstermesini sağlamak

Önce **düzeltmeden** testin kırmızıya dönmesi sağlandı. Aksi halde düzeltmenin işe yaradığı kanıtlanamazdı. Depoya SQL Server'ın kuralı açıkça eklendi:

```csharp
// EfBildirimRepository.GetGecmisAsync
ArgumentOutOfRangeException.ThrowIfNegative(atla);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(al);
```

Yeni servis testleri (`BildirimGecmisi_UcSayfaNumarasiTasmaz_SonVeyaIlkSayfaGosterilir`, `int.MaxValue`, `int.MaxValue / 50 + 2`, `int.MinValue`) çalıştırıldı:

```
[FAIL] BildirimGecmisi_UcSayfaNumarasiTasmaz...(sayfa: 42949674)
[FAIL] BildirimGecmisi_UcSayfaNumarasiTasmaz...(sayfa: 2147483647)
[FAIL] SinirVeHataSayfaTestleri.BuyukSayfaNumarasi_SonSayfayiGosterir
```

## 6. İkinci bulgu: hata neden 500 değil 200 döndü?

Depo koruması eklendikten sonra sayfa testi `< 500` kontrolünü **yine geçti**. Sayfa 200 dönüyordu, ama bildirim listesi yerine bir uyarı kutusu gösteriyordu. Sayfa kodu:

```csharp
catch (ArgumentException ex)
{
    Hata = ex.Message;      // kullanıcıya gösterilir
}
```

`ArgumentOutOfRangeException`, `ArgumentException`'dan türediği için bu `catch`'e düşüyor. Programlama hatası, kullanıcıya İngilizce teknik bir "doğrulama mesajı" olarak gösteriliyor ve günlüğe hata olarak yazılmıyordu. Aynı inceleme sırasında, aynı sayfada bağımsız bir hata daha bulundu: bitiş tarihi `9999-12-31` seçilince `AddDays(1)` taşıyordu. Kullanıcı bu durumda "Value to add was out of range." mesajını görüyordu (bkz. [hata listesi](HataListesi.md) #16).

## 7. Düzeltme

1. **Kök neden:** sayfa numarası çarpımdan önce taşmayacak aralığa sıkıştırıldı. Büyük sayfa zaten son sayfaya indiriliyordu, bu yüzden kullanıcı açısından davranış değişmedi.
   ```csharp
   public const int EnFazlaSayfa = int.MaxValue / SayfaBoyutu;
   sayfa = Math.Clamp(sayfa, 1, EnFazlaSayfa);
   ```
2. **Savunma:** depo negatif atlamayı reddediyor. Aynı hata başka bir yerden gelirse SQLite testinde de görünür.
3. **Hata gizleme:** sayfa yalnızca iş katmanının düz `ArgumentException`'ını (kullanıcıya yönelik doğrulama) yakalıyor. Türetilmiş türler programlama hatasıdır ve 500 + günlük kaydı olarak kalır.
   ```csharp
   private static bool DogrulamaHatasiMi(Exception ex) => ex.GetType() == typeof(ArgumentException);
   catch (ArgumentException ex) when (DogrulamaHatasiMi(ex)) { Hata = ex.Message; }
   ```

Neden `checked` aritmetik değil? `checked` taşmayı `OverflowException`'a çevirir, yani 500 yine olurdu, yalnızca başka bir hata türüyle. Burada doğru davranış hata vermek değil, son sayfayı göstermek.

## 8. Doğrulama

- Tüm testler: **346 / 346 geçti** (yeni regresyon testleri dahil).
- LocalDB'de aynı istekler:
  ```
  /Bildirimler?Sayfa=2147483647            200   (son sayfa)
  /Bildirimler?Sayfa=-2147483648           200   (ilk sayfa)
  /Bildirimler?Bitis=9999-12-31            200
  /Bildirimler?handler=Csv&Bitis=9999-12-31 200
  ```
  Uygulama günlüğünde `fail:` satırı yok.

## 9. Çıkarılan dersler

- **Test ortamı üretimden daha hoşgörülü olmamalı.** SQLite hızlı ve kurulum gerektirmiyor, ama her konuda SQL Server gibi davranmıyor (negatif OFFSET, tür denetimi, büyük/küçük harf karşılaştırması). Kritik kısıtlar kodda açıkça uygulanırsa test ortamında da görünür. Ayrıca şema LocalDB'de de denenmeli. Bu projede her hafta LocalDB'de çalıştırılarak deneniyor; bu hata da orada doğrulandı.
- **Her kullanıcı girdisinin iki ucu var.** Alt sınır düşünülmüş, üst sınır unutulmuştu. Aynı inceleme iki hata daha buldu (`9999-12-31` ve `0001-01-01` tarihleri).
- **Geniş `catch` hatayı düzeltmez, saklar.** Kullanıcıya gösterilecek doğrulama hatası ile programlama hatası ayrı türlerle ayrılmalı.
- **Geçen test her zaman doğru test değildir.** İlk test (`< 500`) hem taşmayı hem gizlenen hatayı kaçırdı. Daha sıkı test (sayfanın gerçekten bildirim listesini göstermesi) ikisini de yakaladı.
