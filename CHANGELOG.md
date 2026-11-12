# Değişiklik Günlüğü

Biçim [Keep a Changelog](https://keepachangelog.com/tr-TR/1.1.0/), sürümleme [Semantic Versioning](https://semver.org/lang/tr/) kurallarına uyar.
`0.x` sürümleri ilk geliştirme aşamasıdır: veri modeli ve arayüz henüz kararlı değildir.

## [0.1.0] - 2026-11-12 (Ara sürüm / vize)

Hafta 3–8 çalışmalarının entegre edilmiş ilk çalışan sürümü.

### Eklendi
- Katmanlı mimari: Sunum (Razor Pages), İş, Veri Erişim (EF Core), Varlıklar (Hafta 3).
- Veritabanı şeması, kısıtlar, indeksler, sentetik örnek veri, CRUD katmanı (Hafta 4).
- Giriş/kayıt, PBKDF2 parola hash'i, Yönetici/Bakıcı/Yaşlı rolleri, hesap kilidi, sahiplik kontrolü (Hafta 5).
- İlaç/aktivite hatırlatma: tekrar kuralları, yaşlı paneli, kaçırılan doz servisi, uyum özeti, alarm (Hafta 6).
- Günlük durum ve aktivite kaydı, geçmiş ekranı, kötü günde anomali olayı, erişilebilir arayüz (Hafta 7).
- Yakın panelinde olaylar için **Gördüm** ve **Çözüldü** işlemleri (Hafta 8).
- Uçtan uca demo senaryosu testi (`UctanUcaTestleri`), olay testleri (`OlayTestleri`).
- Sayfa altında sürüm bilgisi; ortak sürüm `Directory.Build.props`.

### Değişti
- `OlayManager` saati `TimeProvider`'dan alır; `CozulduIsaretleAsync` artık bakıcı Id'si ister.
- Olay türü, seviyesi ve durumu ekranda Türkçe adlarıyla ve seviye rozetiyle gösterilir.

### Düzeltildi
- Olay görüldü/çözüldü işaretlenirken bakıcının yaşlıya atanmış olduğu kontrol edilmiyordu (IDOR).
- Acil butona art arda basmak her seferinde yeni kritik alarm açıyordu; 5 dakika içinde açık acil olay varsa yenisi açılmaz.
- Acil olay ve çözülme zamanı uygulama saatinden bağımsız `DateTime.Now` ile yazılıyordu.

[0.1.0]: https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma/releases/tag/v0.1.0
