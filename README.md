# Yaşlı Bireyler İçin Uzaktan Bakım ve Hatırlatma

Yalnız yaşayan yaşlı bireylerin ilaç, randevu ve günlük rutinlerini hatırlatan; günlük durumlarını kaydeden ve olağan dışı bir durumda (kaçırılan ilaç, acil buton vb.) yakınlarını bilgilendiren web uygulaması.

> **Durum:** Hafta 13: **`v0.5.1`, Test ve hata ayıklama.** 346 test (birim, bileşen, sayfa, uçtan uca), satır kapsamı %98,1 / dal %90,6; uç değer testleriyle bulunan 4 hata düzeltildi. Ayrıntı: [test raporu](docs/TestRaporu.md), [hata listesi](docs/HataListesi.md), [hata ayıklama raporu](docs/HataAyiklamaRaporu.md) · Önceki hafta: [docs/BakimRaporu.md](docs/BakimRaporu.md) · Değişiklikler: [CHANGELOG.md](CHANGELOG.md)

## Modüller

| Modül | Açıklama |
|---|---|
| Yaşlı profili | Kişisel bilgiler, kronik hastalıklar, acil durum notu |
| Hatırlatma | İlaç / randevu / su içme vb. zamanlanmış hatırlatmalar |
| Günlük durum | Yaşlının hatırlatma onayları ve ruh hali bildirimi |
| Anomali bildirimi | Kaçırılan hatırlatma, kötü gün, uzun sessizlik, art arda kaçırılan doz (Hafta 10) |
| Aktivite analizi (yapay zekâ) | Haftalık örüntü değişikliği: kural + Claude API, çıktı doğrulama, kurala yedekleme (Hafta 10) |
| Yakın paneli | Yaşlı başına durum kartı, açık olay rozeti, otomatik yenileme, bildirim tercihi (Hafta 11) |
| Bakım raporu | Dönemsel rapor, grafikler, önceki dönemle karşılaştırma, bildirim geçmişi, CSV (Hafta 12) |
| Acil buton | Tek tıkla yakınlara acil durum bildirimi; konum ve telefona anlık bildirim (Hafta 9); 5 dk görülmezse yeniden bildirim (Hafta 11) |

## Teknolojiler

- C# / .NET 10
- ASP.NET Core Razor Pages
- Entity Framework Core 10 (SQL Server LocalDB)
- Bootstrap 5
- Harici servisler: [ntfy](https://ntfy.sh) (anlık bildirim), [OpenStreetMap Nominatim](https://nominatim.org) (adres)

## Mimari

Katmanlı mimari: **Sunum** (`yaslibakimapp`) → **İş** (`YasliBakim.Business`) → **Veri Erişim** (`YasliBakim.DataAccess`), ortak varlıklar `YasliBakim.Entities` içinde.

- Mimari şema ve klasör yapısı: [docs/Mimari.md](docs/Mimari.md)
- ER diyagramı ve ilişkiler: [docs/ER-Diyagrami.md](docs/ER-Diyagrami.md)
- Veritabanı, kısıtlar, indeksler ve CRUD: [docs/Veritabani.md](docs/Veritabani.md)
- Kimlik doğrulama, roller ve güvenlik notu: [docs/Guvenlik.md](docs/Guvenlik.md)
- İlaç/Aktivite Hatırlatma modülü: [docs/Hatirlatma.md](docs/Hatirlatma.md)
- Günlük Durum ve Aktivite Kaydı modülü: [docs/GunlukDurum.md](docs/GunlukDurum.md)
- Ara sürüm, entegrasyon, demo senaryosu: [docs/AraSurum.md](docs/AraSurum.md)
- Harici API entegrasyonu (konum, bildirim): [docs/Entegrasyon.md](docs/Entegrasyon.md)
- Yakın paneli ve acil durum modülü: [docs/YakinPaneli.md](docs/YakinPaneli.md)
- Bakım raporu, grafikler, bildirim geçmişi: [docs/BakimRaporu.md](docs/BakimRaporu.md)
- Test raporu, düzeltilen hatalar, hata ayıklama: [docs/TestRaporu.md](docs/TestRaporu.md), [docs/HataListesi.md](docs/HataListesi.md), [docs/HataAyiklamaRaporu.md](docs/HataAyiklamaRaporu.md)
- Yapay zekâ bileşeni: [docs/YapayZekaBileseni.md](docs/YapayZekaBileseni.md) · Anomali: [docs/Anomali.md](docs/Anomali.md)
- İlerleme raporu: [docs/IlerlemeRaporu.md](docs/IlerlemeRaporu.md) · Yapay zekâ kullanım günlüğü: [docs/YapayZekaGunlugu.md](docs/YapayZekaGunlugu.md)

## Kurulum ve çalıştırma

Gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download), SQL Server LocalDB (Visual Studio ile gelir).

```bash
git clone <depo-adresi>
cd <depo-klasoru>
dotnet build YasliBakim.slnx
dotnet run --project yaslibakimapp
```

Bağlantı dizesi `yaslibakimapp/appsettings.json` içindeki `DefaultConnection` alanındadır. Uygulama Development ortamında ilk açılışta veritabanını migration ile oluşturur ve sentetik örnek veriyi yükler.

**Gizli ayarlar** depoda tutulmaz. İsteğe bağlı ntfy erişim anahtarı:

```bash
dotnet user-secrets set "Bildirim:Ntfy:Token" "tk_..." --project yaslibakimapp   # geliştirme
# canlı ortamda ortam değişkeni: Bildirim__Ntfy__Token
```

Anahtar olmadan da çalışır (herkese açık ntfy konuları). Ayrıntı: [docs/Entegrasyon.md](docs/Entegrasyon.md#kimlik-doğrulama-ve-gizli-anahtar-yönetimi).

Yapay zekâ bileşeni için Claude API anahtarı (yoksa analiz yalnızca kuralla yapılır):

```bash
dotnet user-secrets set "YapayZeka:ApiKey" "<anahtar>" --project yaslibakimapp   # ya da ortam değişkeni ANTHROPIC_API_KEY
```

Ayrıntı: [docs/YapayZekaBileseni.md](docs/YapayZekaBileseni.md#çalıştırma).

**Demo hesapları** (yalnızca geliştirme ortamında oluşturulur, parola hepsinde `Demo1234`):
`yonetici@ornek.test` (Yönetici), `selin@ornek.test` (Bakıcı), `ayse@ornek.test` (Yaşlı). Tam liste: [docs/Guvenlik.md](docs/Guvenlik.md#demo-hesapları-yalnızca-geliştirme-ortamı).

```bash
dotnet test YasliBakim.slnx      # 346 test: birim, CRUD/kısıt, rol/sahiplik, harici API ve yapay zekâ (sahte HTTP / sahte model), sayfa ve uçtan uca senaryo
dotnet test YasliBakim.slnx --filter UctanUcaTestleri   # yalnızca demo senaryosu
dotnet test YasliBakim.slnx -s YasliBakim.Tests/coverlet.runsettings --collect:"XPlat Code Coverage"   # kod kapsamı
sqlcmd -S "(localdb)\MSSQLLocalDB" -d YasliBakimDb -i database/02_ornek_sorgular.sql   # örnek sorgular
```

## Yol haritası

| Hafta | Konu | Durum |
|---|---|---|
| 3 | Kurulum, mimari ve veri modeli | ✅ |
| 4 | Veritabanı tasarımı ve veri erişim katmanı | ✅ |
| 5 | Kullanıcı yönetimi ve kimlik doğrulama | ✅ |
| 6 | Çekirdek Modül A: İlaç/Aktivite Hatırlatma | ✅ |
| 7 | Günlük Durum ve Aktivite Kaydı | ✅ |
| 8 | Vize: ara sürüm `v0.1.0`, entegrasyon, demo | ✅ |
| 9 | Harici API entegrasyonu: konum / bildirim (`v0.2.0`) | ✅ |
| 10 | Yapay zekâ bileşeni: aktivite anomali tespiti (`v0.3.0`) | ✅ |
| 11 | İleri modül: yakın paneli ve acil durum (`v0.4.0`) | ✅ |
| 12 | Raporlama / bildirimler: bakım raporu (`v0.5.0`) | ✅ |
| 13 | Test ve hata ayıklama (`v0.5.1`) | ✅ |
| 14 | Dokümantasyon, arayüz iyileştirme, dağıtım hazırlığı | ⏳ |
| 15 | Final entegrasyon ve savunma hazırlığı | ⏳ |
