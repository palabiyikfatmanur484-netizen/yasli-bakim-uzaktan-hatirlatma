IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE TABLE [Bakicilar] (
        [Id] int NOT NULL IDENTITY,
        [Ad] nvarchar(50) NOT NULL,
        [Soyad] nvarchar(50) NOT NULL,
        [Eposta] nvarchar(100) NOT NULL,
        [Telefon] nvarchar(20) NOT NULL,
        [Rol] int NOT NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_Bakicilar] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE TABLE [Yaslilar] (
        [Id] int NOT NULL IDENTITY,
        [Ad] nvarchar(50) NOT NULL,
        [Soyad] nvarchar(50) NOT NULL,
        [DogumTarihi] date NOT NULL,
        [Telefon] nvarchar(20) NULL,
        [Adres] nvarchar(250) NULL,
        [KronikHastaliklar] nvarchar(500) NULL,
        [AcilDurumNotu] nvarchar(500) NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_Yaslilar] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Yasli_DogumTarihi] CHECK ([DogumTarihi] >= '1900-01-01')
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE TABLE [Hatirlatmalar] (
        [Id] int NOT NULL IDENTITY,
        [YasliId] int NOT NULL,
        [OlusturanBakiciId] int NULL,
        [Baslik] nvarchar(100) NOT NULL,
        [Aciklama] nvarchar(500) NULL,
        [Tur] int NOT NULL,
        [Saat] time NOT NULL,
        [Tekrar] int NOT NULL,
        [BaslangicTarihi] date NOT NULL,
        [BitisTarihi] date NULL,
        [AktifMi] bit NOT NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_Hatirlatmalar] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Hatirlatma_Tarih] CHECK ([BitisTarihi] IS NULL OR [BitisTarihi] >= [BaslangicTarihi]),
        CONSTRAINT [FK_Hatirlatmalar_Bakicilar_OlusturanBakiciId] FOREIGN KEY ([OlusturanBakiciId]) REFERENCES [Bakicilar] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_Hatirlatmalar_Yaslilar_YasliId] FOREIGN KEY ([YasliId]) REFERENCES [Yaslilar] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE TABLE [YasliBakicilar] (
        [YasliId] int NOT NULL,
        [BakiciId] int NOT NULL,
        [YakinlikDerecesi] nvarchar(30) NULL,
        [BirincilSorumluMu] bit NOT NULL,
        [AtanmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_YasliBakicilar] PRIMARY KEY ([YasliId], [BakiciId]),
        CONSTRAINT [FK_YasliBakicilar_Bakicilar_BakiciId] FOREIGN KEY ([BakiciId]) REFERENCES [Bakicilar] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_YasliBakicilar_Yaslilar_YasliId] FOREIGN KEY ([YasliId]) REFERENCES [Yaslilar] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE TABLE [AktiviteKayitlari] (
        [Id] int NOT NULL IDENTITY,
        [YasliId] int NOT NULL,
        [HatirlatmaId] int NULL,
        [Tur] int NOT NULL,
        [KayitZamani] datetime2 NOT NULL,
        [Durum] int NULL,
        [RuhHali] int NULL,
        [Not] nvarchar(500) NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_AktiviteKayitlari] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AktiviteKaydi_Tur] CHECK (([Tur] = 1 AND [HatirlatmaId] IS NOT NULL AND [Durum] IS NOT NULL) OR ([Tur] = 2 AND [HatirlatmaId] IS NULL AND [RuhHali] IS NOT NULL)),
        CONSTRAINT [FK_AktiviteKayitlari_Hatirlatmalar_HatirlatmaId] FOREIGN KEY ([HatirlatmaId]) REFERENCES [Hatirlatmalar] ([Id]),
        CONSTRAINT [FK_AktiviteKayitlari_Yaslilar_YasliId] FOREIGN KEY ([YasliId]) REFERENCES [Yaslilar] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE TABLE [Olaylar] (
        [Id] int NOT NULL IDENTITY,
        [YasliId] int NOT NULL,
        [AktiviteKaydiId] int NULL,
        [IlgilenenBakiciId] int NULL,
        [Tur] int NOT NULL,
        [Seviye] int NOT NULL,
        [Aciklama] nvarchar(500) NULL,
        [OlusmaZamani] datetime2 NOT NULL,
        [Durum] int NOT NULL,
        [CozulmeZamani] datetime2 NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_Olaylar] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Olay_CozulmeZamani] CHECK ([CozulmeZamani] IS NULL OR [CozulmeZamani] >= [OlusmaZamani]),
        CONSTRAINT [FK_Olaylar_AktiviteKayitlari_AktiviteKaydiId] FOREIGN KEY ([AktiviteKaydiId]) REFERENCES [AktiviteKayitlari] ([Id]),
        CONSTRAINT [FK_Olaylar_Bakicilar_IlgilenenBakiciId] FOREIGN KEY ([IlgilenenBakiciId]) REFERENCES [Bakicilar] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_Olaylar_Yaslilar_YasliId] FOREIGN KEY ([YasliId]) REFERENCES [Yaslilar] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_AktiviteKaydi_Yasli_Zaman] ON [AktiviteKayitlari] ([YasliId], [KayitZamani]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_AktiviteKayitlari_HatirlatmaId] ON [AktiviteKayitlari] ([HatirlatmaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Bakici_Eposta] ON [Bakicilar] ([Eposta]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_Hatirlatma_Yasli_Aktif_Saat] ON [Hatirlatmalar] ([YasliId], [AktifMi], [Saat]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_Hatirlatmalar_OlusturanBakiciId] ON [Hatirlatmalar] ([OlusturanBakiciId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_Olay_Durum_Seviye] ON [Olaylar] ([Durum], [Seviye]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_Olay_Yasli_Zaman] ON [Olaylar] ([YasliId], [OlusmaZamani]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Olaylar_AktiviteKaydiId] ON [Olaylar] ([AktiviteKaydiId]) WHERE [AktiviteKaydiId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_Olaylar_IlgilenenBakiciId] ON [Olaylar] ([IlgilenenBakiciId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_YasliBakici_BakiciId] ON [YasliBakicilar] ([BakiciId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    CREATE INDEX [IX_Yasli_Soyad_Ad] ON [Yaslilar] ([Soyad], [Ad]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023065717_IlkSema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261023065717_IlkSema', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023073856_KullaniciTablosu'
)
BEGIN
    CREATE TABLE [Kullanicilar] (
        [Id] int NOT NULL IDENTITY,
        [Eposta] nvarchar(100) NOT NULL,
        [ParolaHash] nvarchar(200) NOT NULL,
        [Rol] int NOT NULL,
        [BakiciId] int NULL,
        [YasliId] int NULL,
        [AktifMi] bit NOT NULL,
        [BasarisizGirisSayisi] int NOT NULL,
        [KilitBitisZamani] datetime2 NULL,
        [SonGirisZamani] datetime2 NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_Kullanicilar] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Kullanici_Rol] CHECK (([Rol] = 1 AND [BakiciId] IS NULL AND [YasliId] IS NULL) OR ([Rol] = 2 AND [BakiciId] IS NOT NULL AND [YasliId] IS NULL) OR ([Rol] = 3 AND [YasliId] IS NOT NULL AND [BakiciId] IS NULL)),
        CONSTRAINT [FK_Kullanicilar_Bakicilar_BakiciId] FOREIGN KEY ([BakiciId]) REFERENCES [Bakicilar] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Kullanicilar_Yaslilar_YasliId] FOREIGN KEY ([YasliId]) REFERENCES [Yaslilar] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023073856_KullaniciTablosu'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Kullanicilar_BakiciId] ON [Kullanicilar] ([BakiciId]) WHERE [BakiciId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023073856_KullaniciTablosu'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Kullanicilar_YasliId] ON [Kullanicilar] ([YasliId]) WHERE [YasliId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023073856_KullaniciTablosu'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Kullanici_Eposta] ON [Kullanicilar] ([Eposta]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261023073856_KullaniciTablosu'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261023073856_KullaniciTablosu', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030080342_HatirlatmaTakibi'
)
BEGIN
    DROP INDEX [IX_AktiviteKayitlari_HatirlatmaId] ON [AktiviteKayitlari];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030080342_HatirlatmaTakibi'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] DROP CONSTRAINT [CK_AktiviteKaydi_Tur];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030080342_HatirlatmaTakibi'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] ADD [PlanlananZaman] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030080342_HatirlatmaTakibi'
)
BEGIN
    UPDATE a
    SET a.PlanlananZaman = DATEADD(SECOND, DATEDIFF(SECOND, CAST('00:00' AS time), h.Saat),
                                   CAST(CAST(a.KayitZamani AS date) AS datetime2))
    FROM AktiviteKayitlari a
    JOIN Hatirlatmalar h ON h.Id = a.HatirlatmaId
    WHERE a.Tur = 1 AND a.PlanlananZaman IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030080342_HatirlatmaTakibi'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_AktiviteKaydi_Hatirlatma_Planlanan] ON [AktiviteKayitlari] ([HatirlatmaId], [PlanlananZaman]) WHERE [HatirlatmaId] IS NOT NULL AND [PlanlananZaman] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030080342_HatirlatmaTakibi'
)
BEGIN
    EXEC(N'ALTER TABLE [AktiviteKayitlari] ADD CONSTRAINT [CK_AktiviteKaydi_Tur] CHECK (([Tur] = 1 AND [HatirlatmaId] IS NOT NULL AND [Durum] IS NOT NULL AND [PlanlananZaman] IS NOT NULL) OR ([Tur] = 2 AND [HatirlatmaId] IS NULL AND [RuhHali] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030080342_HatirlatmaTakibi'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261030080342_HatirlatmaTakibi', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] DROP CONSTRAINT [CK_AktiviteKaydi_Tur];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] ADD [AgriSeviyesi] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] ADD [Kategori] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] ADD [KaydedenBakiciId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] ADD [SureDakika] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    CREATE INDEX [IX_AktiviteKayitlari_KaydedenBakiciId] ON [AktiviteKayitlari] ([KaydedenBakiciId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    EXEC(N'ALTER TABLE [AktiviteKayitlari] ADD CONSTRAINT [CK_AktiviteKaydi_Agri] CHECK ([AgriSeviyesi] IS NULL OR [AgriSeviyesi] BETWEEN 0 AND 10)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    EXEC(N'ALTER TABLE [AktiviteKayitlari] ADD CONSTRAINT [CK_AktiviteKaydi_Sure] CHECK ([SureDakika] IS NULL OR [SureDakika] BETWEEN 1 AND 480)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    EXEC(N'ALTER TABLE [AktiviteKayitlari] ADD CONSTRAINT [CK_AktiviteKaydi_Tur] CHECK (([Tur] = 1 AND [HatirlatmaId] IS NOT NULL AND [Durum] IS NOT NULL AND [PlanlananZaman] IS NOT NULL) OR ([Tur] = 2 AND [HatirlatmaId] IS NULL AND [RuhHali] IS NOT NULL) OR ([Tur] = 3 AND [HatirlatmaId] IS NULL AND [Kategori] IS NOT NULL AND [SureDakika] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    ALTER TABLE [AktiviteKayitlari] ADD CONSTRAINT [FK_AktiviteKayitlari_Bakicilar_KaydedenBakiciId] FOREIGN KEY ([KaydedenBakiciId]) REFERENCES [Bakicilar] ([Id]) ON DELETE SET NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106075117_GunlukDurumVeAktivite'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106075117_GunlukDurumVeAktivite', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    ALTER TABLE [Olaylar] ADD [Adres] nvarchar(250) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    ALTER TABLE [Olaylar] ADD [Boylam] float NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    ALTER TABLE [Olaylar] ADD [Enlem] float NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    ALTER TABLE [Olaylar] ADD [KonumDogrulugu] float NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    ALTER TABLE [Bakicilar] ADD [BildirimKonusu] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    CREATE TABLE [Bildirimler] (
        [Id] int NOT NULL IDENTITY,
        [OlayId] int NOT NULL,
        [BakiciId] int NULL,
        [Kanal] int NOT NULL,
        [Durum] int NOT NULL,
        [DenemeSayisi] int NOT NULL,
        [SonrakiDenemeZamani] datetime2 NOT NULL,
        [GonderimZamani] datetime2 NULL,
        [HariciId] nvarchar(100) NULL,
        [Hata] nvarchar(500) NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_Bildirimler] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Bildirim_Deneme] CHECK ([DenemeSayisi] >= 0),
        CONSTRAINT [CK_Bildirim_Gonderim] CHECK ([Durum] <> 2 OR [GonderimZamani] IS NOT NULL),
        CONSTRAINT [FK_Bildirimler_Bakicilar_BakiciId] FOREIGN KEY ([BakiciId]) REFERENCES [Bakicilar] ([Id]),
        CONSTRAINT [FK_Bildirimler_Olaylar_OlayId] FOREIGN KEY ([OlayId]) REFERENCES [Olaylar] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    EXEC(N'ALTER TABLE [Olaylar] ADD CONSTRAINT [CK_Olay_Konum] CHECK (([Enlem] IS NULL AND [Boylam] IS NULL) OR ([Enlem] BETWEEN -90 AND 90 AND [Boylam] BETWEEN -180 AND 180))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    CREATE INDEX [IX_Bildirim_Durum_Sonraki] ON [Bildirimler] ([Durum], [SonrakiDenemeZamani]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    CREATE INDEX [IX_Bildirimler_BakiciId] ON [Bildirimler] ([BakiciId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    CREATE INDEX [IX_Bildirimler_OlayId] ON [Bildirimler] ([OlayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217210647_KonumVeBildirim'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217210647_KonumVeBildirim', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217213207_AktiviteAnalizi'
)
BEGIN
    CREATE TABLE [AktiviteAnalizleri] (
        [Id] int NOT NULL IDENTITY,
        [YasliId] int NOT NULL,
        [AnalizZamani] datetime2 NOT NULL,
        [DonemBaslangic] datetime2 NOT NULL,
        [DonemBitis] datetime2 NOT NULL,
        [KuralDuzeyi] int NOT NULL,
        [YapayZekaDuzeyi] int NULL,
        [SonucDuzeyi] int NOT NULL,
        [Kaynak] int NOT NULL,
        [Gerekceler] nvarchar(2000) NULL,
        [Oneri] nvarchar(500) NULL,
        [OzetJson] nvarchar(2000) NOT NULL,
        [YapayZekaYaniti] nvarchar(4000) NULL,
        [Hata] nvarchar(500) NULL,
        [Model] nvarchar(64) NULL,
        [OlayId] int NULL,
        [OlusturmaTarihi] datetime2 NOT NULL,
        CONSTRAINT [PK_AktiviteAnalizleri] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AktiviteAnalizleri_Olaylar_OlayId] FOREIGN KEY ([OlayId]) REFERENCES [Olaylar] ([Id]),
        CONSTRAINT [FK_AktiviteAnalizleri_Yaslilar_YasliId] FOREIGN KEY ([YasliId]) REFERENCES [Yaslilar] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217213207_AktiviteAnalizi'
)
BEGIN
    CREATE INDEX [IX_AktiviteAnalizi_Yasli_Zaman] ON [AktiviteAnalizleri] ([YasliId], [AnalizZamani]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217213207_AktiviteAnalizi'
)
BEGIN
    CREATE INDEX [IX_AktiviteAnalizleri_OlayId] ON [AktiviteAnalizleri] ([OlayId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217213207_AktiviteAnalizi'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217213207_AktiviteAnalizi', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217214437_YakinPaneliVeAcilDurum'
)
BEGIN
    ALTER TABLE [Olaylar] ADD [BildirimPlanlandi] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217214437_YakinPaneliVeAcilDurum'
)
BEGIN
    ALTER TABLE [Olaylar] ADD [YukseltmeZamani] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217214437_YakinPaneliVeAcilDurum'
)
BEGIN
    ALTER TABLE [Bildirimler] ADD [YukseltmeMi] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217214437_YakinPaneliVeAcilDurum'
)
BEGIN
    ALTER TABLE [Bakicilar] ADD [EnAzBildirimSeviyesi] int NOT NULL DEFAULT 3;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217214437_YakinPaneliVeAcilDurum'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Olay_BildirimPlanlanmamis] ON [Olaylar] ([BildirimPlanlandi]) WHERE [BildirimPlanlandi] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217214437_YakinPaneliVeAcilDurum'
)
BEGIN
    EXEC(N'ALTER TABLE [Bakicilar] ADD CONSTRAINT [CK_Bakici_BildirimSeviyesi] CHECK ([EnAzBildirimSeviyesi] BETWEEN 1 AND 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217214437_YakinPaneliVeAcilDurum'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217214437_YakinPaneliVeAcilDurum', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217220113_BakimRaporu'
)
BEGIN
    ALTER TABLE [Olaylar] ADD [GorulmeZamani] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217220113_BakimRaporu'
)
BEGIN
    EXEC(N'ALTER TABLE [Olaylar] ADD CONSTRAINT [CK_Olay_GorulmeZamani] CHECK ([GorulmeZamani] IS NULL OR [GorulmeZamani] >= [OlusmaZamani])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217220113_BakimRaporu'
)
BEGIN
    CREATE INDEX [IX_Bildirim_Olusturma] ON [Bildirimler] ([OlusturmaTarihi]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217220113_BakimRaporu'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217220113_BakimRaporu', N'10.0.13');
END;

COMMIT;
GO

