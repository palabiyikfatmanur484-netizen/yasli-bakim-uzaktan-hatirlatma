# İlerleme Raporu: Ara Sürüm v0.1.0 (Hafta 8)

> **Final durum (Hafta 15, 18.12.2026):** `v1.0.0` etiketlendi. 388 / 388 test geçiyor, GitHub Actions ile her push'ta çalışıyor. Hafta 9–15'in tümü aşağıdaki "Sonraki aşama" listesinde ✅ ile işaretli. Son durum, sayılar ve demo: [Savunma.md](Savunma.md). Aşağıdaki bölümler Hafta 8 ara sürüm raporunun kendisidir.

**Tarih:** 12.11.2026 · **Sürüm:** `v0.1.0` · **Test:** 126 / 126 geçiyor

## Özet

Proje planlanan takvimde. Kullanıcı yönetimi, veritabanı ve iki çekirdek modül (hatırlatma; günlük durum ve aktivite) tamamlandı ve uçtan uca birlikte çalışıyor. Bu hafta modüller entegre edildi, entegrasyonda bulunan 6 sorun giderildi ve ilk ara sürüm etiketlendi.

## Tamamlananlar

| Hafta | Çıktı | Durum |
|---|---|---|
| 3 | Katmanlı iskelet (4 proje), ER diyagramı, mimari şema | ✅ |
| 4 | 7 tablo, FK/CHECK/UNIQUE kısıtları, indeksler, sentetik örnek veri, CRUD katmanı | ✅ |
| 5 | Giriş/kayıt, PBKDF2 parola hash'i, roller (Yönetici/Bakıcı/Yaşlı), hesap kilidi, sahiplik (IDOR) kontrolü | ✅ |
| 6 | Hatırlatma: tekrar kuralları, yaşlı paneli (Yaptım/Atla), kaçırılan doz servisi, uyum özeti, alarm | ✅ |
| 7 | Günlük durum (ruh hali, ağrı), aktivite kaydı, geçmiş ekranı, kötü günde anomali, erişilebilir arayüz | ✅ |
| 8 | **Entegrasyon:** olay yaşam döngüsü (Gördüm/Çözüldü), olay sahipliği, ortak saat, acil tekrar kuralı, uçtan uca test, sürüm `v0.1.0`, demo senaryosu | ✅ |

## Sayılarla

| Ölçü | Değer |
|---|---|
| Katman / proje | 4 + 1 test projesi |
| Tablo | 7 (`Kullanicilar`, `Yaslilar`, `Bakicilar`, `YasliBakicilar`, `Hatirlatmalar`, `AktiviteKayitlari`, `Olaylar`) |
| Sayfa | 13 Razor sayfası |
| Otomatik test | 126 (birim, servis+veritabanı, sayfa/HTTP, uçtan uca) |
| Roller | 3 |

## Bu hafta karşılaşılan sorunlar

- **Olaylar üretiliyor ama kapatılamıyordu.** Modül testleri geçiyordu; eksik ancak uçtan uca senaryo yazılınca görüldü. Yakın paneline işaretleme eklendi. Ayrıntı: [AraSurum.md](AraSurum.md#bu-hafta-yapılan-entegrasyon-ve-düzeltmeler).
- **Farklı saat kaynakları.** Bir servis `DateTime.Now`, diğerleri `TimeProvider` kullanıyordu; birleştirildi.
- **Örnek veri gürültüsü.** Her açılışta geçmiş günlerin hatırlatmaları kaçırıldı sayıldığından bakıcı panelinde çok olay birikiyor. Bilinen sınır olarak kaydedildi, bir sonraki aşamada ele alınacak.

## Sonraki aşama (Hafta 9+)

Öncelik sırasıyla:

1. ✅ **Harici API entegrasyonu (Hafta 9, `v0.2.0`):** acil butonda konum, yakınlara ntfy ile anlık bildirim. Ayrıntı: [Entegrasyon.md](Entegrasyon.md).
1. ✅ **Anomali modülü (Hafta 10, `v0.3.0`):** uzun süre hiç durum bildirmeme (sessizlik) uyarısı, art arda kaçırılan doz için seviye yükseltme, olay listesinde filtre ve toplu kapatma. Ayrıntı: [Anomali.md](Anomali.md).
1. ✅ **Yakın paneli ve acil durum (Hafta 11, `v0.4.0`):** durum kartları, açık olay rozeti, kendiliğinden yenileme, görülmeyen acilin yükseltilmesi, bildirim tercihi. Ayrıntı: [YakinPaneli.md](YakinPaneli.md).
1. ✅ **Bakım raporu ve bildirimler (Hafta 12, `v0.5.0`):** dönemsel rapor, grafikler, eksik veri uyarıları, bildirim geçmişi, CSV, saklama süresi. Ayrıntı: [BakimRaporu.md](BakimRaporu.md).
1. ✅ **Test ve hata ayıklama (Hafta 13, `v0.5.1`):** 346 test, kapsam %98,1 / %90,6, uç değer testleriyle 4 hata. Ayrıntı: [TestRaporu.md](TestRaporu.md), [HataListesi.md](HataListesi.md).
1. ✅ **Dokümantasyon, arayüz, dağıtım (Hafta 14, `v0.6.0`):** kurulum/dağıtım rehberi, teknik doküman, erişilebilirlik iyileştirmeleri, Production ayarı, Docker, sağlık kontrolü; dağıtım denemesinde 3 hata. Ayrıntı: [Kurulum.md](Kurulum.md), [TeknikDokumantasyon.md](TeknikDokumantasyon.md), [Erisilebilirlik.md](Erisilebilirlik.md).
1. ✅ **Final entegrasyon ve savunma (Hafta 15, `v1.0.0`):** yetki matrisi ve final senaryosu (35 test), LocalDB'de aynı matris, CI, savunma belgesi. Ayrıntı: [Savunma.md](Savunma.md).
2. **Yönetici ekranları** (açık kaldı): yaşlı hesabı açma, bakıcı-yaşlı atama/kaldırma (şu an yalnızca örnek veriyle).
3. **Güvenlik** (açık kaldı): IP tabanlı hız sınırlama (`AddRateLimiter`).
4. Her modül sonrası: uçtan uca senaryonun genişletilmesi, sürüm artırımı (`0.2.0`, …) ve CHANGELOG.

## Riskler

| Risk | Önlem |
|---|---|
| Entegrasyonun yine sona kalması | Her yeni modül, `UctanUcaTestleri`'ne kendi adımını ekleyerek bitmiş sayılacak |
| Gerçek kişisel/sağlık verisi kullanımı (KVKK) | Yalnızca sentetik veri (`@ornek.test`, `0500 000 …`); testle kontrol ediliyor |
| AI ile üretilen kodun açıklanamaması | Her AI katkısı [günlükte](YapayZekaGunlugu.md) kayıtlı, test ile doğrulanıyor ve dokümanda açıklanıyor |
