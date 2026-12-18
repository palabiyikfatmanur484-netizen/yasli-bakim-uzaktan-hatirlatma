# Mimari Şema

Proje **katmanlı mimari** (Sunum / İş / Veri) ile kurulmuştur. Her katman ayrı bir C# projesidir. Bağımlılıklar yalnızca yukarıdan aşağıya doğrudur.

```mermaid
flowchart TB
    U([Kullanıcı: Yaşlı / Bakıcı / Yakın]) --> P

    subgraph P["Sunum Katmanı — yaslibakimapp (ASP.NET Core Razor Pages)"]
        P1[Pages/*.cshtml + PageModel]
        P2[wwwroot: css, js, bootstrap]
        P3[Program.cs: DI kayıtları]
    end

    subgraph B["İş Katmanı — YasliBakim.Business"]
        B1[Abstract: IYasliService ...]
        B2[Concrete: YasliManager ...<br/>iş kuralları, doğrulama]
    end

    subgraph D["Veri Erişim Katmanı — YasliBakim.DataAccess"]
        D1[Abstract: IGenericRepository&lt;T&gt;]
        D2[Concrete: EfGenericRepository&lt;T&gt;]
        D3[Context: YasliBakimDbContext]
    end

    subgraph E["Varlık Katmanı — YasliBakim.Entities"]
        E1[Concrete: Yasli, Bakici, Hatirlatma,<br/>AktiviteKaydi, Olay, YasliBakici]
        E2[Enums: HatirlatmaTuru, OlayTuru ...]
    end

    DB[(SQL Server<br/>YasliBakimDb)]

    P --> B
    B --> D
    D --> DB
    P -.-> E
    B -.-> E
    D -.-> E
```

## Klasör yapısı

Güncel hâli (Hafta 14). Modül–sayfa–servis eşlemesi: [TeknikDokumantasyon.md](TeknikDokumantasyon.md#2-modüller).

```
YasliBakim.slnx
├── YasliBakim.Entities/        Varlık sınıfları ve enum'lar (hiçbir katmana bağımlı değil)
├── YasliBakim.DataAccess/      EF Core: repository'ler, DbContext (kısıt, indeks), migration'lar, sentetik örnek veri
├── YasliBakim.Business/        İş katmanı
│   ├── Abstract/ Concrete/     Servis arayüzleri ve Manager'lar
│   ├── Kurallar/               Saf iş kuralları (anomali, bildirim, rapor, yakın paneli …)
│   ├── Zamanlama/              Hatırlatma tekrar ve onay penceresi hesabı
│   ├── Raporlama/              Rapor modeli, CSV yazıcı
│   ├── Entegrasyon/ YapayZeka/ Harici servis arayüzleri (bildirim kanalı, konum, model)
│   ├── Guvenlik/               PBKDF2 parola özeti
│   └── IsKuraliHatasi.cs       Kullanıcıya gösterilen tek hata tipi
├── yaslibakimapp/              Sunum katmanı (Razor Pages)
│   ├── Pages/                  Sayfalar (Hesap, Panelim, Aktiviteler, Rapor, Bildirimler, Durum …)
│   ├── Entegrasyon/            ntfy, Nominatim, Claude HTTP gerçeklemeleri
│   ├── Servisler/              Arka plan servisleri, sağlık kontrolü
│   ├── Guvenlik/               Claim'ler, roller, oturum ve sahiplik kontrolü
│   ├── Grafikler/              Sunucuda SVG grafik üretimi
│   ├── Kultur.cs               tr-TR biçimlendirme
│   └── appsettings*.json       Gizli olmayan ayarlar (Production: bağlantı dizesi boş)
├── YasliBakim.Tests/           xUnit: birim, bileşen (SQLite), sayfa ve uçtan uca testler
├── database/                   İdempotent şema betiği ve örnek SQL sorguları
├── docs/                       Tasarım, modül, test ve dağıtım belgeleri
├── Dockerfile, docker-compose.yml, .env.example
└── Directory.Build.props       Sürüm numarası (SemVer)
```

## Gerekçeler

- **Sorumlulukların ayrılması:** Sayfalar (Razor Pages) veritabanını doğrudan bilmez; yalnızca servis arayüzlerini çağırır. Veritabanı değişirse (ör. SQL Server → SQLite) sadece DataAccess katmanı değişir.
- **Abstract / Concrete ayrımı:** Üst katmanlar arayüze bağımlıdır, somut sınıf `Program.cs` içinde Dependency Injection ile verilir. Bu sayede test için sahte (mock) sınıflar kullanılabilir.
- **Ayrı Entities projesi:** Varlıklar tüm katmanlarca kullanılır, ancak hiçbir katmana bağımlı değildir. Bu döngüsel bağımlılığı önler.
- **Generic repository:** Altı varlık için aynı CRUD kodunu tekrar yazmamak için kullanılır.

## Bağımlılık yönü

| Proje | Referans verdiği projeler |
|---|---|
| YasliBakim.Entities | — |
| YasliBakim.DataAccess | Entities |
| YasliBakim.Business | Entities, DataAccess |
| yaslibakimapp | Entities, DataAccess, Business |
