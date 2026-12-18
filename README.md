# Yaşlı Bireyler İçin Uzaktan Bakım ve Hatırlatma

Yalnız yaşayan yaşlı bireylerin ilaç, randevu ve günlük rutinlerini hatırlatan; günlük durumlarını kaydeden ve olağan dışı bir durumda (kaçırılan ilaç, acil buton vb.) yakınlarını bilgilendiren web uygulaması.

> **Durum:** **`v1.0.0`, final sürüm (Hafta 15).** 388 test; her push'ta GitHub Actions ile derlenip test edilir. Başlangıç için: [Kurulum ve dağıtım](docs/Kurulum.md) · [Teknik dokümantasyon](docs/TeknikDokumantasyon.md) · [Savunma ve demo](docs/Savunma.md) · Değişiklikler: [CHANGELOG.md](CHANGELOG.md)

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
- Harici servisler: [ntfy](https://ntfy.sh) (anlık bildirim), [OpenStreetMap Nominatim](https://nominatim.org) (adres), [Claude API](https://docs.claude.com) (isteğe bağlı aktivite analizi)
- Test: xUnit, bellekte SQLite, WebApplicationFactory
- Dağıtım: Docker (çok aşamalı imaj), ortam değişkenleriyle yapılandırma

## Mimari

Katmanlı mimari: **Sunum** (`yaslibakimapp`) → **İş** (`YasliBakim.Business`) → **Veri Erişim** (`YasliBakim.DataAccess`), ortak varlıklar `YasliBakim.Entities` içinde.

- **Kurulum, ortam değişkenleri, canlıya alma:** [docs/Kurulum.md](docs/Kurulum.md)
- **Teknik dokümantasyon (modüller, uç noktalar, arka plan işleri, hata yönetimi):** [docs/TeknikDokumantasyon.md](docs/TeknikDokumantasyon.md)
- Arayüz ve erişilebilirlik: [docs/Erisilebilirlik.md](docs/Erisilebilirlik.md)
- **Final entegrasyon, demo betiği, savunma:** [docs/Savunma.md](docs/Savunma.md)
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
git clone https://github.com/palabiyikfatmanur484-netizen/yasli-bakim-uzaktan-hatirlatma.git
cd yasli-bakim-uzaktan-hatirlatma
dotnet build YasliBakim.slnx
dotnet run --project yaslibakimapp
```

Uygulama Development ortamında ilk açılışta veritabanını (LocalDB) migration ile oluşturur ve sentetik örnek veriyi yükler. Hiçbir anahtar gerekmez. Sorun giderme: [docs/Kurulum.md](docs/Kurulum.md#sık-karşılaşılan-sorunlar).

**Yapılandırma** ortam değişkenleriyle ezilir (`Bölüm:Anahtar` → `Bölüm__Anahtar`). Canlıda en az `ASPNETCORE_ENVIRONMENT=Production` ve `ConnectionStrings__DefaultConnection` gerekir; verilmezse uygulama nedenini yazarak durur. Tam liste ve Docker ile çalıştırma (`docker compose up`): [docs/Kurulum.md](docs/Kurulum.md#2-yapılandırma-ve-ortam-değişkenleri).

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
dotnet test YasliBakim.slnx      # 388 test: birim, CRUD/kısıt, rol/sahiplik, harici API ve yapay zekâ (sahte HTTP / sahte model), sayfa ve uçtan uca senaryo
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
| 14 | Dokümantasyon, arayüz iyileştirme, dağıtım hazırlığı (`v0.6.0`) | ✅ |
| 15 | Final entegrasyon ve savunma hazırlığı (`v1.0.0`) | ✅ |
