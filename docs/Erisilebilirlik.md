# Arayüz ve Erişilebilirlik İyileştirmeleri (Hafta 14)

Uygulamanın birincil kullanıcısı **yaşlı bir birey**. Görme keskinliği azalmış olabilir, telefonla kullanıyor olabilir, ince motor becerisi zayıf olabilir. İkinci kullanıcı, telaş anında bildirime bakan **yakını**. İyileştirmeler bu iki kişiye göre seçildi. Ölçüt olarak [WCAG 2.2](https://www.w3.org/TR/WCAG22/) başarı kriterleri kullanıldı.

| Dosya | Değişiklik |
|---|---|
| [`Pages/Shared/_Layout.cshtml`](../yaslibakimapp/Pages/Shared/_Layout.cshtml) | İçeriğe geç bağlantısı, menü etiketleri, `aria-current`, Türkçe başlık ve alt bilgi |
| [`wwwroot/css/site.css`](../yaslibakimapp/wwwroot/css/site.css) | Yazı boyutu, odak halkası, hareket azaltma |
| [`Pages/Durum.cshtml`](../yaslibakimapp/Pages/Durum.cshtml) | 404 / 400 için Türkçe sayfa |
| [`Pages/Error.cshtml`](../yaslibakimapp/Pages/Error.cshtml), [`Pages/Privacy.cshtml`](../yaslibakimapp/Pages/Privacy.cshtml) | Şablondan kalan İngilizce metin yerine Türkçe ve gerçek içerik |
| [`YasliBakim.Business/IsKuraliHatasi.cs`](../YasliBakim.Business/IsKuraliHatasi.cs) | Kullanıcı yalnızca iş kuralı mesajı görür, teknik hata mesajı görmez |

## Yapılanlar

| # | Sorun (önce) | Kimi etkiliyordu | Çözüm | WCAG |
|---|---|---|---|---|
| 1 | Şablonun mobildeki yazı boyutu **14px** | Yaşlı kullanıcı (paneli telefondan kullanıyor) | Her ekranda en az 16px, geniş ekranda 17px. Bootstrap ölçüleri `rem` olduğu için düğmeler ve boşluklar da birlikte büyüdü | 1.4.4 Metni yeniden boyutlandırma |
| 2 | Klavye odağı yalnızca açık mavi gölgeydi; bazı öğelerde hiç görünmüyordu | Klavye / anahtar cihaz kullanan, az gören | Tüm öğelerde 3px koyu lacivert çizgi + beyaz hale (`:focus-visible`). Fareyle tıklamada görünmez, klavyede görünür | 2.4.7 Odak görünür, 2.4.11 Odak gizlenmez |
| 3 | Her sayfada önce tüm menüyü dolaşmak gerekiyordu | Klavye ve ekran okuyucu kullanıcısı | Sayfanın ilk öğesi "İçeriğe geç" bağlantısı (yalnızca odaklanınca görünür) | 2.4.1 Blokları atlama |
| 4 | Menüde hangi sayfada olunduğu belli değildi | Herkes; ekran okuyucu kullanıcısı hiç bilemiyordu | Bulunulan sayfa `aria-current="page"` ile bildirilir, görsel olarak kalın + altı çizili gösterilir (yalnızca renkle değil) | 1.3.1, 1.4.1 Rengin tek başına kullanılmaması |
| 5 | Menü düğmesi "Toggle navigation" diyordu ve var olmayan bir kimliğe bağlıydı | Ekran okuyucu kullanıcısı | "Menüyü aç / kapat", `aria-controls="anaMenu"`; menüye `aria-label="Ana menü"` | 4.1.2 Ad, rol, değer |
| 6 | Bazı hata/bilgi kutularında rol yoktu; form gönderilince ekran okuyucu hatayı okumuyordu | Ekran okuyucu kullanıcısı | Hata kutularında `role="alert"`, bilgi kutularında `role="status"` (diğer 15 kutuda zaten vardı; eksik 4 tamamlandı) | 4.1.3 Durum mesajları |
| 7 | Hata sayfası İngilizce ve geliştiriciye yönelikti ("Development Mode … ASPNETCORE_ENVIRONMENT") | Herkes | Türkçe, sakin bir açıklama, ne yapılacağı ve yöneticiye iletilecek hata kodu | 3.1.1 Sayfanın dili, 3.3.3 Hata önerisi |
| 8 | 404 / 400'de tarayıcının boş sayfası | Herkes | Türkçe "Sayfa bulunamadı" sayfası; durum kodu korunur | 3.3.1 Hata tanımlama |
| 9 | Bazı hata durumlarında kullanıcıya .NET'in İngilizce teknik mesajı gösteriliyordu ("Value to add was out of range") | Herkes | Sayfalar yalnızca `IsKuraliHatasi` yakalar; teknik hata, hata sayfasına düşer ve günlüğe yazılır. Bu değişiklik **2 gizli hatayı** ortaya çıkardı ([HataListesi.md](HataListesi.md) #19, #20) | 3.3.1 |
| 10 | Gizlilik sayfası şablon metniydi ("Use this page to detail …") | Yaşlı ve yakını | Hangi veri tutulur, kim görür, dışarıya ne gider (ntfy'ye yaşlının adı ve açıklama gider; açıkça yazıldı), ne kadar saklanır | — |
| 11 | Sekme başlığı ve alt bilgi "yaslibakimapp" | Herkes | "Yaşlı Bakım" | 2.4.2 Sayfa başlığı |
| 12 | Gün adları sunucunun diline bağlıydı (İngilizce sunucuda "Mon") | Herkes (canlıda) | Kültür tr-TR'ye sabitlendi ([Kurulum.md](Kurulum.md#sözlü-sınav-soruları-hafta-14)) | 3.1.1 |
| 13 | Animasyonlar her durumda açıktı | Hareket hassasiyeti olan | `prefers-reduced-motion` ayarında geçişler kapanır | 2.3.3 |

Önceki haftalarda zaten yapılmış olanlar, bu hafta bozulmadığı kontrol edildi:
- Yaşlı panelinde en az 48×48px dokunma alanı olan büyük seçim düğmeleri (Hafta 7).
- Grafiklerin yanında tablo görünümü; SVG'lerde `role="img"` ve açıklayıcı `aria-label` (Hafta 12).
- Yaşlı panelinde tek dokunuşla acil buton.
- Otomatik yenilemenin, kullanıcı bir şey yazarken durması ve kapatılabilmesi (Hafta 11, WCAG 2.2.1).

![Giriş sayfası, mobil genişlik (Hafta 14 sonrası)](gorseller/giris-mobil.png)

*Giriş sayfası, ~500px genişlikte: 16px metin, tam genişlikte alanlar, menü düğmesi, Türkçe alt bilgi.*

## Nasıl denendi

- **Otomatik testler:** Türkçe 404 sayfası ve durum kodunun korunması, sunucu dili İngilizceyken gün adlarının Türkçe kalması (`DagitimTestleri`, `SunucuDiliTestleri`). Mevcut 346 test yeni hata tipiyle tekrar geçti.
- **Ekran görüntüsü:** Edge'in başsız (headless) modunda mobil ve masaüstü genişlikte giriş ve gizlilik sayfaları çekilip incelendi. İlk mobil görüntüde alanlar sağdan kesik görünüyordu. Ölçünce tarayıcının başsız modda en az 496px pencere açıp görüntüyü 390px'te kırptığı anlaşıldı; gerçek bir taşma yoktu.
- **Klavye:** Tab ile ilk durak "İçeriğe geç", sonra menü, sonra form. Odak halkası her durakta görünür.

## Bilinen eksikler

- Gerçek bir ekran okuyucuyla (NVDA, TalkBack) uçtan uca deneme yapılmadı; yalnızca işaretleme (markup) düzeyinde kontrol edildi.
- Otomatik erişilebilirlik taraması (axe, Lighthouse) bu makinede Node olmadığı için çalıştırılmadı.
- Renk karşıtlığı Bootstrap'ın varsayılanına dayanıyor. Uygulamaya özgü renkler ölçüldü: odak laciverti `#0a3d91` beyaz zeminde 10,05:1. Grafik mavisi `#257de0` 4,13:1; grafik öğesi için gereken 3:1'i (1.4.11) geçer, ama metin için gereken 4,5:1'in altında kalır. Bu yüzden grafikteki yazılar seri renginde değil, koyu gri yazılır. Bootstrap'ın kendi renkleri sayfa sayfa ölçülmedi.
- Yazı boyutunu kullanıcının kendisinin büyütebileceği bir ayar yok; tarayıcının yakınlaştırması kullanılıyor.

Yapay zekâ kullanımı: [YapayZekaGunlugu.md](YapayZekaGunlugu.md#hafta-14-ayrıntısı).
