using Microsoft.EntityFrameworkCore;
using YasliBakim.Entities.Concrete;

namespace YasliBakim.DataAccess.Context;

public class YasliBakimDbContext : DbContext
{
    public YasliBakimDbContext(DbContextOptions<YasliBakimDbContext> options) : base(options)
    {
    }

    public DbSet<Yasli> Yaslilar => Set<Yasli>();
    public DbSet<Bakici> Bakicilar => Set<Bakici>();
    public DbSet<YasliBakici> YasliBakicilar => Set<YasliBakici>();
    public DbSet<Hatirlatma> Hatirlatmalar => Set<Hatirlatma>();
    public DbSet<AktiviteKaydi> AktiviteKayitlari => Set<AktiviteKaydi>();
    public DbSet<Olay> Olaylar => Set<Olay>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<AktiviteAnalizi> AktiviteAnalizleri => Set<AktiviteAnalizi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Yasli>(e =>
        {
            e.ToTable("Yaslilar", t =>
                t.HasCheckConstraint("CK_Yasli_DogumTarihi", "[DogumTarihi] >= '1900-01-01'"));

            e.Property(x => x.Ad).HasMaxLength(50).IsRequired();
            e.Property(x => x.Soyad).HasMaxLength(50).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(20);
            e.Property(x => x.Adres).HasMaxLength(250);
            e.Property(x => x.KronikHastaliklar).HasMaxLength(500);
            e.Property(x => x.AcilDurumNotu).HasMaxLength(500);

            // Yaşlı listesi soyada göre sıralanıp aranır.
            e.HasIndex(x => new { x.Soyad, x.Ad }).HasDatabaseName("IX_Yasli_Soyad_Ad");
        });

        modelBuilder.Entity<Bakici>(e =>
        {
            // Hafta 11: bildirim tercihi geçerli bir olay seviyesi olmalı (1 Düşük … 4 Kritik).
            e.ToTable("Bakicilar", t => t.HasCheckConstraint("CK_Bakici_BildirimSeviyesi", "[EnAzBildirimSeviyesi] BETWEEN 1 AND 4"));

            e.Property(x => x.Ad).HasMaxLength(50).IsRequired();
            e.Property(x => x.Soyad).HasMaxLength(50).IsRequired();
            e.Property(x => x.Eposta).HasMaxLength(100).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(20).IsRequired();
            e.Property(x => x.BildirimKonusu).HasMaxLength(64);

            // Giriş e-posta ile yapılacak: hem arama hızı hem tekrar kaydın engellenmesi için.
            e.HasIndex(x => x.Eposta).IsUnique().HasDatabaseName("UX_Bakici_Eposta");
        });

        // N-N: Yaşlı <-> Bakıcı, ara tablo YasliBakici (bileşik anahtar)
        modelBuilder.Entity<YasliBakici>(e =>
        {
            e.ToTable("YasliBakicilar");

            e.HasKey(x => new { x.YasliId, x.BakiciId });
            e.HasOne(x => x.Yasli).WithMany(y => y.Bakicilar)
                .HasForeignKey(x => x.YasliId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Bakici).WithMany(b => b.Yaslilar)
                .HasForeignKey(x => x.BakiciId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.YakinlikDerecesi).HasMaxLength(30);

            // Bileşik PK (YasliId, BakiciId) "bu yaşlının bakıcıları" sorgusunu karşılar;
            // "bu bakıcının yaşlıları" sorgusu için BakiciId üzerinde ayrı indeks gerekir.
            e.HasIndex(x => x.BakiciId).HasDatabaseName("IX_YasliBakici_BakiciId");
        });

        // 1-N: Yaşlı -> Hatırlatma, Bakıcı -> Hatırlatma (oluşturan)
        modelBuilder.Entity<Hatirlatma>(e =>
        {
            e.ToTable("Hatirlatmalar", t =>
                t.HasCheckConstraint("CK_Hatirlatma_Tarih",
                    "[BitisTarihi] IS NULL OR [BitisTarihi] >= [BaslangicTarihi]"));

            e.Property(x => x.Baslik).HasMaxLength(100).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(500);
            e.HasOne(x => x.Yasli).WithMany(y => y.Hatirlatmalar)
                .HasForeignKey(x => x.YasliId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.OlusturanBakici).WithMany(b => b.OlusturduguHatirlatmalar)
                .HasForeignKey(x => x.OlusturanBakiciId).OnDelete(DeleteBehavior.SetNull);

            // En sık sorgu: "bu yaşlının aktif hatırlatmaları, saate göre".
            // YasliId ile başladığı için FK indeksinin yerini de tutar.
            e.HasIndex(x => new { x.YasliId, x.AktifMi, x.Saat }).HasDatabaseName("IX_Hatirlatma_Yasli_Aktif_Saat");
        });

        // 1-N: Yaşlı -> AktiviteKaydi, Hatırlatma -> AktiviteKaydi, Bakıcı -> AktiviteKaydi (kaydeden)
        modelBuilder.Entity<AktiviteKaydi>(e =>
        {
            // Türe göre zorunlu alanlar: onayda hatırlatma + durum + planlanan zaman,
            // günlük durumda ruh hali, aktivitede kategori + süre. Hatırlatma yalnızca onayda dolu olabilir.
            e.ToTable("AktiviteKayitlari", t =>
            {
                t.HasCheckConstraint("CK_AktiviteKaydi_Tur",
                    "([Tur] = 1 AND [HatirlatmaId] IS NOT NULL AND [Durum] IS NOT NULL AND [PlanlananZaman] IS NOT NULL) OR " +
                    "([Tur] = 2 AND [HatirlatmaId] IS NULL AND [RuhHali] IS NOT NULL) OR " +
                    "([Tur] = 3 AND [HatirlatmaId] IS NULL AND [Kategori] IS NOT NULL AND [SureDakika] IS NOT NULL)");
                t.HasCheckConstraint("CK_AktiviteKaydi_Agri", "[AgriSeviyesi] IS NULL OR [AgriSeviyesi] BETWEEN 0 AND 10");
                t.HasCheckConstraint("CK_AktiviteKaydi_Sure", "[SureDakika] IS NULL OR [SureDakika] BETWEEN 1 AND 480");
            });

            e.Property(x => x.Not).HasMaxLength(500);
            e.HasOne(x => x.Yasli).WithMany(y => y.AktiviteKayitlari)
                .HasForeignKey(x => x.YasliId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Hatirlatma).WithMany(h => h.AktiviteKayitlari)
                .HasForeignKey(x => x.HatirlatmaId).OnDelete(DeleteBehavior.NoAction);
            // Bakıcı silinirse girdiği kayıtlar yaşlının geçmişinde kalır, yalnızca "kaydeden" boşalır.
            e.HasOne(x => x.KaydedenBakici).WithMany(b => b.KaydettigiAktiviteler)
                .HasForeignKey(x => x.KaydedenBakiciId).OnDelete(DeleteBehavior.SetNull);

            // Yaşlının zaman çizelgesi: tarihe göre son kayıtlar.
            e.HasIndex(x => new { x.YasliId, x.KayitZamani }).HasDatabaseName("IX_AktiviteKaydi_Yasli_Zaman");

            // Bir hatırlatmanın her tekrarı en fazla bir kez yanıtlanır (çift onay / çift alarm engeli).
            // HatirlatmaId ile başladığı için FK indeksinin yerini de tutar.
            e.HasIndex(x => new { x.HatirlatmaId, x.PlanlananZaman }).IsUnique()
                .HasDatabaseName("UX_AktiviteKaydi_Hatirlatma_Planlanan");
        });

        // 1-N: Yaşlı -> Olay, Bakıcı -> Olay (ilgilenen); 1-1 (0..1): AktiviteKaydi -> Olay
        modelBuilder.Entity<Olay>(e =>
        {
            e.ToTable("Olaylar", t =>
            {
                t.HasCheckConstraint("CK_Olay_CozulmeZamani",
                    "[CozulmeZamani] IS NULL OR [CozulmeZamani] >= [OlusmaZamani]");
                // Hafta 12: ilk tepki olaydan önce olamaz (tepki süresi raporu negatif çıkmasın).
                t.HasCheckConstraint("CK_Olay_GorulmeZamani",
                    "[GorulmeZamani] IS NULL OR [GorulmeZamani] >= [OlusmaZamani]");
                // Hafta 9: konum ya hiç yok ya da enlem ve boylam birlikte, geçerli aralıkta.
                t.HasCheckConstraint("CK_Olay_Konum",
                    "([Enlem] IS NULL AND [Boylam] IS NULL) OR " +
                    "([Enlem] BETWEEN -90 AND 90 AND [Boylam] BETWEEN -180 AND 180)");
            });

            e.Property(x => x.Aciklama).HasMaxLength(500);
            e.Property(x => x.Adres).HasMaxLength(250);
            e.Ignore(x => x.KonumVarMi);
            e.HasOne(x => x.Yasli).WithMany(y => y.Olaylar)
                .HasForeignKey(x => x.YasliId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.IlgilenenBakici).WithMany(b => b.IlgilendigiOlaylar)
                .HasForeignKey(x => x.IlgilenenBakiciId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.AktiviteKaydi).WithOne()
                .HasForeignKey<Olay>(x => x.AktiviteKaydiId).OnDelete(DeleteBehavior.NoAction);

            // Yakın paneli: açık olaylar, önce en kritik olanlar.
            e.HasIndex(x => new { x.Durum, x.Seviye }).HasDatabaseName("IX_Olay_Durum_Seviye");
            e.HasIndex(x => new { x.YasliId, x.OlusmaZamani }).HasDatabaseName("IX_Olay_Yasli_Zaman");
            // Hafta 11: bildirim planlayıcısının sorgusu; yalnızca planlanmamış (az sayıda) satırı tutan süzgeçli indeks.
            e.HasIndex(x => x.BildirimPlanlandi).HasFilter("[BildirimPlanlandi] = 0").HasDatabaseName("IX_Olay_BildirimPlanlanmamis");
        });

        // Hafta 9 – 1-N: Olay -> Bildirim, Bakıcı -> Bildirim (alıcı)
        modelBuilder.Entity<Bildirim>(e =>
        {
            e.ToTable("Bildirimler", t =>
            {
                t.HasCheckConstraint("CK_Bildirim_Deneme", "[DenemeSayisi] >= 0");
                t.HasCheckConstraint("CK_Bildirim_Gonderim", "[Durum] <> 2 OR [GonderimZamani] IS NOT NULL");
            });

            e.Property(x => x.Hata).HasMaxLength(500);
            e.Property(x => x.HariciId).HasMaxLength(100);

            // Olay silinirse (ya da yaşlı silinip olayları silinirse) bildirim kayıtları da silinir.
            e.HasOne(x => x.Olay).WithMany(o => o.Bildirimler)
                .HasForeignKey(x => x.OlayId).OnDelete(DeleteBehavior.Cascade);
            // Bakıcı -> Olay (ilgilenen, SET NULL) -> Bildirim (CASCADE) yolu zaten var; SQL Server aynı tabloya ikinci
            // bir cascade yoluna izin vermez. Bu yüzden veritabanında NO ACTION, alan NULL'a BakiciManager.SilAsync'te çekilir.
            e.HasOne(x => x.Bakici).WithMany(b => b.AldigiBildirimler)
                .HasForeignKey(x => x.BakiciId).OnDelete(DeleteBehavior.ClientSetNull);

            // Arka plan servisinin sorgusu: bekleyen ve zamanı gelmiş bildirimler.
            e.HasIndex(x => new { x.Durum, x.SonrakiDenemeZamani }).HasDatabaseName("IX_Bildirim_Durum_Sonraki");
            // Hafta 12: bildirim geçmişi (en yeni önce) ve saklama süresi temizliği bu sütuna göre sorgular.
            e.HasIndex(x => x.OlusturmaTarihi).HasDatabaseName("IX_Bildirim_Olusturma");
        });

        // Hafta 10 – 1-N: Yasli -> AktiviteAnalizi; analiz olay açtıysa Olay -> AktiviteAnalizi (0..1)
        modelBuilder.Entity<AktiviteAnalizi>(e =>
        {
            e.ToTable("AktiviteAnalizleri");
            e.Property(x => x.Gerekceler).HasMaxLength(2000);
            e.Property(x => x.Oneri).HasMaxLength(500);
            e.Property(x => x.OzetJson).HasMaxLength(2000).IsRequired();
            e.Property(x => x.YapayZekaYaniti).HasMaxLength(4000);
            e.Property(x => x.Hata).HasMaxLength(500);
            e.Property(x => x.Model).HasMaxLength(64);

            e.HasOne(x => x.Yasli).WithMany()
                .HasForeignKey(x => x.YasliId).OnDelete(DeleteBehavior.Cascade);
            // Yasli -> Olay (CASCADE) yolu zaten var; SQL Server ikinci cascade yoluna izin vermez: NO ACTION, EF alanı boşaltır.
            e.HasOne(x => x.Olay).WithMany()
                .HasForeignKey(x => x.OlayId).OnDelete(DeleteBehavior.ClientSetNull);

            // Panel ve zamanlayıcı sorgusu: yaşlının en son analizi.
            e.HasIndex(x => new { x.YasliId, x.AnalizZamani }).HasDatabaseName("IX_AktiviteAnalizi_Yasli_Zaman");
        });

        // 1-1 (0..1): Bakici -> Kullanici, Yasli -> Kullanici
        modelBuilder.Entity<Kullanici>(e =>
        {
            // Rol ile bağlı kayıt tutarlı olmalı: bakıcı hesabı yalnız bakıcıya, yaşlı hesabı yalnız yaşlıya bağlanır.
            e.ToTable("Kullanicilar", t =>
                t.HasCheckConstraint("CK_Kullanici_Rol",
                    "([Rol] = 1 AND [BakiciId] IS NULL AND [YasliId] IS NULL) OR " +
                    "([Rol] = 2 AND [BakiciId] IS NOT NULL AND [YasliId] IS NULL) OR " +
                    "([Rol] = 3 AND [YasliId] IS NOT NULL AND [BakiciId] IS NULL)"));

            e.Property(x => x.Eposta).HasMaxLength(100).IsRequired();
            e.Property(x => x.ParolaHash).HasMaxLength(200).IsRequired();

            // Giriş sorgusu e-posta ile yapılır; aynı e-posta ile iki hesap açılamaz.
            e.HasIndex(x => x.Eposta).IsUnique().HasDatabaseName("UX_Kullanici_Eposta");

            e.HasOne(x => x.Bakici).WithOne()
                .HasForeignKey<Kullanici>(x => x.BakiciId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Yasli).WithOne()
                .HasForeignKey<Kullanici>(x => x.YasliId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
