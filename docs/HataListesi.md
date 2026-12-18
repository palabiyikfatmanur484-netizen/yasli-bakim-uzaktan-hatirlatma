# Düzeltilen Hata Listesi (Hafta 13, Hafta 14'te güncellendi)

Proje boyunca bulunup düzeltilen hatalar, nasıl bulundukları ve hangi testin bunları bir daha olmaktan koruduğu. Kaynaklar: [CHANGELOG](../CHANGELOG.md) "Düzeltildi" bölümleri, haftalık dokümanlar ve [yapay zekâ kullanım günlüğü](YapayZekaGunlugu.md). Bir hatanın baştan sona ayıklanışı: [Hata Ayıklama Raporu](HataAyiklamaRaporu.md) (#15).

**Bulunma yolu:** *Entegrasyon* (modüller birleştirilirken), *Canlı deneme* (LocalDB / gerçek servisle), *İnceleme* (kod okuma), *Sınır testi* (uç değer testi), *Ekran görüntüsü*, *Test* (yazılan test kırmızıya döndü), *Dağıtım denemesi* (yayın çıktısı canlı ayarlarla).

| # | Hafta | Hata | Etki | Nasıl bulundu | Kök neden | Düzeltme | Koruyan test |
|---|---|---|---|---|---|---|---|
| 1 | 7 | Sayfa testleri Türkçe metni bulamıyordu | Testler yanlış kırmızı | Test | Razor çıktısı `ş`, `ı` gibi harfleri `&#x15F;` biçiminde kodluyor | Sayfa metni `WebUtility.HtmlDecode` ile çözülüp karşılaştırılıyor | Tüm `*SayfaTestleri` |
| 2 | 8 | Olayları kapatan ekran yoktu | Açık olay listesi sürekli büyüyor, "kim ilgileniyor" girilemiyor | Entegrasyon | `GorulduIsaretleAsync` hiçbir sayfadan çağrılmıyordu | Genel Bakış'a Gördüm / Çözüldü | `OlaySayfaTestleri`, `UctanUcaTestleri` |
| 3 | 8 | **IDOR:** başka bakıcının yaşlısının olayı kapatılabiliyordu | Yetkisiz veri değişikliği | İnceleme | Serviste sahiplik denetimi yoktu, olay kimliği formdan geliyordu | `YasliBakicilar` denetimi, `UnauthorizedAccessException` → Erişim engellendi | `OlayTestleri`, `OlaySayfaTestleri` |
| 4 | 8 | Olay zamanı `DateTime.Now` ile yazılıyordu | Zamanlar farklı saat kaynağından; test edilemez | İnceleme | `TimeProvider` enjekte edilmemişti | `TimeProvider` | `AcilButon_KritikOlayAcar_ZamaniUygulamaSaatindenGelir` |
| 5 | 8 | Acil butona art arda basmak birden çok kritik alarm açıyordu | Yakınlara aynı olay için 2–3 alarm | Entegrasyon (demo) | Açık acil olay kontrolü yoktu | 5 dk içinde açık acil olay varsa aynısı döner | `AcilButon_BesDakikaIcindeTekrarBasilirsaAyniOlayDoner`, `AcilButon_BesDakikaSonraVeyaCozulduktenSonraYeniOlayAcar` |
| 6 | 8 | Yapay zekânın yazdığı bir test her durumda geçiyordu | Test hiçbir şeyi doğrulamıyordu | İnceleme | Yanlış soyad ("Ayşe Yılmaz") kontrol ediliyordu | Gerçek soyad (Örnekoğlu); ayrıca atanmış bakıcının bu adı **gördüğü** de kontrol ediliyor (testin kırılabildiği görüldü) | İlgili sayfa testi |
| 7 | 9 | Türkçe bölgede konum koordinatı virgüllü okunabilirdi | 39,93 yerine 3993 gibi yanlış konum | İnceleme (yazarken) | Sayı model bağlamada sunucu kültürüyle çözülüyor | Konum metin olarak alınıp `InvariantCulture` ile çevriliyor | `HaritaAdresi_TurkceKulturdeDeNoktaKullanir`, `AcilButon_KonumlaKaydedilir_HerAtanmisYakinaBildirimYazilir_PanelHaritaGosterir` |
| 8 | 9 | Hiçbir yakının bildirim konusu yokken adres de çözülmüyordu | Panelde konum var, adres yok | Canlı deneme | Adres sorgusu bildirim gönderiminin içindeydi | Adres sorgusu konu kontrolünden önce | `HicbirYakinaGonderilmese_DeAdresBulunur` |
| 9 | 10 | Test verisinde dönem sınırı hatası | Test yanlış kırmızı | Test | "7 gün önce 09:00" kaydı, sınır "şimdi − 7 gün 12:00" olduğu için önceki döneme düştü | Test verisi şimdiye göre kaydırıldı (üretim kodu doğruydu) | `OzetCikar_IkiDonemiAyirir_UyumuVeOrtalamalariHesaplar` |
| 10 | 10 | Belgede doğrulanmamış iddia ("model ruh hali ölçeğini ters okuyabiliyordu") | Belge gerçekte olmamış bir gözlemi anlatıyordu | İnceleme | Gerçek API ile deneme yapılmamıştı | Tarafsız ifade; sahte çıktılar "gerçek model çıktısı değildir" diye etiketlendi | — (belge) |
| 11 | 12 | Bildirim kayıtlarının oluşturulma zamanı `DateTime.Now` ile yazılıyordu | Bildirim geçmişi ve saklama süresi uygulama saatinden bağımsız | İnceleme | `BaseEntity` varsayılanı | `OlusturmaTarihi = simdi` | `Bildirim_OlusturmaZamaniUygulamaSaatindenAlinir` |
| 12 | 12 | SVG grafik metinlerinde Türkçe harfler `&#x11F;` biçiminde kodlanıyordu | Ekran okuyucu metni ve kaynak okunaksız | Test | `HtmlEncoder.Default` yalnızca ASCII'yi olduğu gibi bırakıyor | `HtmlEncoder.Create(UnicodeRanges.All)` | `Svg_Cizgi_...` (`aria-label` kontrolü) |
| 13 | 12 | Grafikte "Çok kötü" eksen etiketi kesiliyor, yazılar ~8 px | Okunabilirlik | Ekran görüntüsü | Sabit 44 birim sol boşluk; 640 birim görünüm küçük kartta küçülüyordu | Sol boşluk en uzun etikete göre; 560 birim, 12 px; referans etiketine hale | Görsel kontrol (ekran görüntüsü) |
| 14 | 12 | Test verisi veritabanı kısıtlarını ihlal ediyordu; bir beklenen değer yanlış hesaplanmıştı | Test yanlış kırmızı | Test | Aktivitede kategori yok, süre 500 (en çok 480); tepki süresi 5 gün yazılmış, doğrusu 4 gün 4 saat | Test verisi düzeltildi (üretim kodu doğruydu) | `Rapor_VeritabanindanHesaplanir...` |
| 15 | 13 | **Çok büyük sayfa numarası SQL Server'da 500** | Bildirim geçmişi çöküyor | Sınır testi + LocalDB | `(sayfa − 1) × 50` taştı → negatif OFFSET; SQLite bunu yutuyordu | Sayfa `[1, int.MaxValue/50]`; depo negatif atlamayı reddediyor | `BildirimGecmisi_UcSayfaNumarasiTasmaz...`, `Depo_NegatifAtlamayiReddeder...`, `BuyukSayfaNumarasi_SonSayfayiGosterir` |
| 16 | 13 | Bitiş tarihi 31.12.9999 seçilince teknik hata mesajı | Geçerli girdi reddediliyor, kullanıcı "Value to add was out of range" görüyor | Sınır testi | "Bitiş günü dahil" için `AddDays(1)`; ertesi gün yok | Takvimin son günü = üst sınır yok | `TakviminSonGunu_BitisOlarakKabulEdilir` |
| 17 | 13 | Geniş `catch (ArgumentException)` programlama hatalarını kullanıcıya "doğrulama mesajı" olarak gösteriyordu | Hata gizleniyor, günlüğe düşmüyor; teknik ayrıntı kullanıcıya | Hata ayıklama (#15 sırasında) | `ArgumentOutOfRangeException` da `ArgumentException`'dan türüyor | Bildirim geçmişinde yalnızca düz `ArgumentException` yakalanıyor | #15 ve #16 testleri |
| 18 | 13 | Aktivite geçmişinde bitiş 01.01.0001 → 500 | Sayfa çöküyor | Sınır testi | Varsayılan başlangıç `Bitis.AddDays(-6)` taşıyordu (`try` dışında) | En erken tarihte durulur | `AktiviteGecmisi_UcTarihlerdeSunucuHatasiVermez` (5 durum) |
| 19 | 14 | Aktivite geçmişinde bitiş 31.12.9999 → kullanıcıya "Value to add was out of range" | Geçerli girdi reddediliyor, İngilizce teknik mesaj | Hata tipi daraltılınca (#17'nin kalıcı çözümü) test kırmızıya döndü | Serviste `bitis.AddDays(1)`; sayfadaki geniş `catch` taşmayı "doğrulama mesajı" gibi gösteriyordu | Takvimin son gününde üst sınır `DateTime.MaxValue` | `Gecmis_TakviminUclarindaTasmaz`, `AktiviteGecmisi_UcTarihlerdeSunucuHatasiVermez` |
| 20 | 14 | Aktivite geçmişinde başlangıç 01.01.0001 → aynı teknik mesaj | Aynı | Aynı | Günlük özet döngüsü `gun.AddDays(-1)` ile takvimin başından geriye gidiyordu | Döngü gün numarasıyla (`DayNumber`) | Aynı |
| 21 | 14 | Gün adları ve ondalık ayırıcı sunucunun diline bağlıydı | Linux konteynerinde / İngilizce sunucuda "Pzt" yerine "Mon", form sayıları farklı okunur | Dağıtım denemesi (inceleme) | Kültür hiç ayarlanmamıştı; geliştirme makinesi tr-TR olduğu için görünmüyordu | `Kultur.cs`: istek ve arka plan için tr-TR | `SunucuDiliIngilizceOlsaBile_GunAdlariTurkce` (düzeltme kaldırılınca kırıldığı görüldü) |

## Özet

| Bulunma yolu | Sayı |
|---|---|
| İnceleme (kod / belge okuma) | 6 (#3, #4, #6, #7, #10, #11) |
| Test (yazılan test kırmızıya döndü) | 4 (#1, #9, #12, #14) |
| Sınır testi | 4 (#15, #16, #17, #18) |
| Hata tipinin daraltılması | 2 (#19, #20) |
| Dağıtım denemesi | 1 (#21) |
| Entegrasyon / demo | 2 (#2, #5) |
| Canlı deneme | 1 (#8) |
| Ekran görüntüsü | 1 (#13) |

- 21 hatanın 4'ü test kodunun ya da test verisinin hatasıydı (#1, #6, #9, #14). Testler de kod olduğu için hata içerir; "test geçiyor" ile "doğru şey test ediliyor" aynı değildir (#6 bunun en açık örneği).
- 3 güvenlik ya da veri doğruluğu hatası (#3, #7, #15) en önemlileri; üçü de artık testle korunuyor.
- Hafta 13'teki dört hatanın hepsi **sınır değerlerinden** çıktı. Kapsam %98 iken bulundular: kapsam bir satırın çalıştığını gösterir, her girdide doğru çalıştığını göstermez.

## Kalan risk (Hafta 13) → çözüldü (Hafta 14)

Hafta 13'te geniş `catch (ArgumentException)` kalıbının dört yerde daha kaldığı yazılmıştı. Hafta 14'te iş katmanının kullanıcıya gösterilecek 44 hatasının tamamı tek bir tipe, `IsKuraliHatasi`'na geçirildi. Sayfalar artık yalnızca bu tipi yakalıyor. Tahmin edilenden kötüsü çıktı: "şu anda yalnızca doğrulama hataları oluşabilir" varsayımı yanlıştı. Daraltma yapılır yapılmaz iki gizli taşma hatası (#19, #20) testte kırmızıya döndü. Hafta 13'teki sınır testleri bu durumları zaten deniyordu, ama geniş `catch` hatayı 200 yanıtlı bir "doğrulama mesajına" çevirdiği için geçiyordu.
