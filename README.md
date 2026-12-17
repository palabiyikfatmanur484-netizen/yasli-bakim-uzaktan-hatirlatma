# Yaşlı Bireyler İçin Uzaktan Bakım ve Hatırlatma

Yalnız yaşayan yaşlı bireylerin ilaç, randevu ve günlük rutinlerini hatırlatan; günlük durumlarını kaydeden ve olağan dışı bir durumda (kaçırılan ilaç, acil buton vb.) yakınlarını bilgilendiren web uygulaması.

> **Durum:** Hafta 9: **`v0.2.0`, Harici API entegrasyonu.** Acil butonda konum (tarayıcı + OpenStreetMap Nominatim) ve yakınlara anlık bildirim (ntfy REST API, yeniden deneme, hata yönetimi). Ayrıntı: [docs/Entegrasyon.md](docs/Entegrasyon.md) · Değişiklikler: [CHANGELOG.md](CHANGELOG.md)

## Modüller

| Modül | Açıklama |
|---|---|
| Yaşlı profili | Kişisel bilgiler, kronik hastalıklar, acil durum notu |
| Hatırlatma | İlaç / randevu / su içme vb. zamanlanmış hatırlatmalar |
| Günlük durum | Yaşlının hatırlatma onayları ve ruh hali bildirimi |
| Anomali bildirimi | Kaçırılan hatırlatma veya olağan dışı durumda uyarı |
| Yakın paneli | Bakıcı ve aile yakınlarının takip ekranı |
| Acil buton | Tek tıkla yakınlara acil durum bildirimi; konum ve telefona anlık bildirim (Hafta 9) |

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

**Demo hesapları** (yalnızca geliştirme ortamında oluşturulur, parola hepsinde `Demo1234`):
`yonetici@ornek.test` (Yönetici), `selin@ornek.test` (Bakıcı), `ayse@ornek.test` (Yaşlı). Tam liste: [docs/Guvenlik.md](docs/Guvenlik.md#demo-hesapları-yalnızca-geliştirme-ortamı).

```bash
dotnet test YasliBakim.slnx      # 161 test: birim, CRUD/kısıt, rol/sahiplik, harici API (sahte HTTP), sayfa ve uçtan uca senaryo
dotnet test YasliBakim.slnx --filter UctanUcaTestleri   # yalnızca demo senaryosu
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
| 10 | Yapay zekâ bileşeni: aktivite anomali tespiti | ⏳ |
| 11 | İleri modül: yakın paneli ve acil durum | ⏳ |
| 12 | Raporlama / bildirimler: bakım raporu | ⏳ |
| 13 | Test ve hata ayıklama | ⏳ |
| 14 | Dokümantasyon, arayüz iyileştirme, dağıtım hazırlığı | ⏳ |
| 15 | Final entegrasyon ve savunma hazırlığı | ⏳ |
