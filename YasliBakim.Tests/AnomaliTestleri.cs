using YasliBakim.Business.Concrete;
using YasliBakim.Business.Kurallar;
using YasliBakim.DataAccess.Concrete;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Tests;

// Hafta 10: anomali ve bildirim modülü — uzun sessizlik uyarısı ve art arda alınmayan ilaçta seviye yükseltme.
public class AnomaliTestleri : IDisposable
{
    private readonly TestVeritabani _db = new();
    private static readonly DateTime Bugun = DateTime.Today;
    private static readonly DateTime Dun = Bugun.AddDays(-1);
    private readonly SabitSaat _saat = new(Bugun.AddHours(10));
    private readonly AnomaliManager _anomali;
    private readonly HatirlatmaTakipManager _takip;
    private readonly Yasli _yasli;
    private readonly Kullanici _hesap;

    public AnomaliTestleri()
    {
        var c = _db.Context;
        var aktiviteRepo = new EfAktiviteKaydiRepository(c);
        var olayRepo = new EfOlayRepository(c);
        _anomali = new AnomaliManager(new EfKullaniciRepository(c), aktiviteRepo, olayRepo, _saat);
        _takip = new HatirlatmaTakipManager(new EfHatirlatmaRepository(c), aktiviteRepo, olayRepo, _saat);

        _yasli = new Yasli { Ad = "Test", Soyad = "Yaşlı", DogumTarihi = new DateOnly(1945, 1, 1) };
        _hesap = new Kullanici { Eposta = "yasli@ornek.test", ParolaHash = "x", Rol = KullaniciRolu.Yasli, Yasli = _yasli,
                                 OlusturmaTarihi = Bugun.AddDays(-7) };
        c.AddRange(_yasli, _hesap);
        c.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private void GunlukDurumEkle(DateTime zaman, Yasli? yasli = null)
    {
        _db.Context.AktiviteKayitlari.Add(new AktiviteKaydi
        {
            Yasli = yasli ?? _yasli, Tur = AktiviteTuru.GunlukDurum, RuhHali = RuhHali.Iyi, KayitZamani = zaman, OlusturmaTarihi = zaman,
        });
        _db.Context.SaveChanges();
    }

    private List<Olay> Olaylar(OlayTuru tur) =>
        _db.Context.Olaylar.Where(o => o.Tur == tur).OrderBy(o => o.Id).ToList();

    // ---------- Sessizlik ----------

    [Fact]
    public async Task Sessizlik_OnIkiSaatiGecinceGunduzYuksekSeviyeOlayAcar()
    {
        GunlukDurumEkle(Dun.AddHours(20));            // dün 20:00, şimdi 10:00 → 14 saat

        Assert.Equal(1, await _anomali.SessizlikleriIsleAsync());

        var olay = Assert.Single(Olaylar(OlayTuru.Sessizlik));
        Assert.Equal((_yasli.Id, OlaySeviyesi.Yuksek, OlayDurumu.Acik), (olay.YasliId, olay.Seviye, olay.Durum));
        Assert.Contains("14 saattir", olay.Aciklama);
    }

    [Fact]
    public async Task Sessizlik_OnIkiSaattenAzsaOlayYok()
    {
        GunlukDurumEkle(Bugun.AddMinutes(1));         // 00:01, şimdi 10:00 → yaklaşık 10 saat

        Assert.Equal(0, await _anomali.SessizlikleriIsleAsync());
    }

    [Fact]
    public async Task Sessizlik_GeceUyarilmaz_SabahDokuzdaUyarilir()
    {
        GunlukDurumEkle(Dun.AddHours(12));
        _saat.Ayarla(Bugun.AddHours(7));              // 19 saat sessizlik ama gece

        Assert.Equal(0, await _anomali.SessizlikleriIsleAsync());

        _saat.Ayarla(Bugun.AddHours(9));
        Assert.Equal(1, await _anomali.SessizlikleriIsleAsync());
    }

    [Fact]
    public async Task Sessizlik_AyniDonemIcinTekOlay_YeniKayittanSonrakiSessizlikYeniOlayAcar()
    {
        GunlukDurumEkle(Dun.AddHours(8));
        Assert.Equal(1, await _anomali.SessizlikleriIsleAsync());

        // Bakıcı kapatsa bile aynı sessizlik dönemi için ikinci olay açılmaz (her 10 dakikada bir alarm olmaz).
        var ilk = Olaylar(OlayTuru.Sessizlik).Single();
        ilk.Durum = OlayDurumu.Cozuldu;
        ilk.CozulmeZamani = _saat.GetLocalNow().DateTime;
        _db.Context.SaveChanges();
        _saat.IleriAl(TimeSpan.FromHours(2));
        Assert.Equal(0, await _anomali.SessizlikleriIsleAsync());

        // Yaşlı yeniden kayıt bırakır (12:00) → dönem kapanır. Ertesi gün 10:00'da (22 saat) yeni dönem → yeni olay.
        GunlukDurumEkle(_saat.GetLocalNow().DateTime);
        _saat.Ayarla(Bugun.AddDays(1).AddHours(10));
        Assert.Equal(1, await _anomali.SessizlikleriIsleAsync());
        Assert.Equal(2, Olaylar(OlayTuru.Sessizlik).Count);
    }

    [Fact]
    public async Task Sessizlik_SistemOtomatikKacirildiKaydiYasamBelirtisiSayilmaz()
    {
        GunlukDurumEkle(Dun.AddHours(8));
        var h = new Hatirlatma { Yasli = _yasli, Baslik = "İlaç", Tur = HatirlatmaTuru.Ilac, Saat = new TimeOnly(7, 0),
                                 Tekrar = TekrarTipi.Gunluk, BaslangicTarihi = DateOnly.FromDateTime(Dun) };
        _db.Context.AddRange(h, new AktiviteKaydi
        {
            Yasli = _yasli, Hatirlatma = h, Tur = AktiviteTuru.HatirlatmaOnayi, Durum = AktiviteDurumu.Kacirildi,
            PlanlananZaman = Bugun.AddHours(7), KayitZamani = Bugun.AddHours(9),
        });
        _db.Context.SaveChanges();

        Assert.Equal(1, await _anomali.SessizlikleriIsleAsync());
        Assert.Contains("26 saattir", Olaylar(OlayTuru.Sessizlik).Single().Aciklama);
    }

    [Fact]
    public async Task Sessizlik_GirisYasamBelirtisiSayilir()
    {
        GunlukDurumEkle(Dun.AddHours(8));
        _hesap.SonGirisZamani = Bugun.AddHours(8);
        _db.Context.SaveChanges();

        Assert.Equal(0, await _anomali.SessizlikleriIsleAsync());
    }

    [Fact]
    public async Task Sessizlik_HesabiOlmayanVePasifHesapliYasliIcinOlayAcilmaz()
    {
        var hesapsiz = new Yasli { Ad = "Hesapsız", Soyad = "Yaşlı", DogumTarihi = new DateOnly(1945, 1, 1) };
        var pasif = new Yasli { Ad = "Pasif", Soyad = "Yaşlı", DogumTarihi = new DateOnly(1945, 1, 1) };
        _db.Context.AddRange(hesapsiz, pasif, new Kullanici { Eposta = "pasif@ornek.test", ParolaHash = "x", Rol = KullaniciRolu.Yasli,
                                                              Yasli = pasif, AktifMi = false, OlusturmaTarihi = Bugun.AddDays(-7) });
        _db.Context.SaveChanges();

        // Üçünden de 7 gündür haber yok; yalnızca aktif hesabı olan uyarılır. Hiç kaydı yoksa hesabın açılışından sayılır.
        Assert.Equal(1, await _anomali.SessizlikleriIsleAsync());
        Assert.Equal(_yasli.Id, Olaylar(OlayTuru.Sessizlik).Single().YasliId);
    }

    // ---------- Seviye yükseltme ----------

    // Dünden beri her gün 08:00 / 14:00 / 20:00'de üç ayrı ilaç. Geçmiş tarihli olduğu için doğrudan veritabanına eklenir.
    private List<Hatirlatma> UcOgunIlacEkle(HatirlatmaTuru tur = HatirlatmaTuru.Ilac)
    {
        var liste = new[] { 8, 14, 20 }.Select(saat => new Hatirlatma
        {
            Yasli = _yasli, Baslik = $"{tur} {saat:00}", Tur = tur, Saat = new TimeOnly(saat, 0), Tekrar = TekrarTipi.Gunluk,
            BaslangicTarihi = DateOnly.FromDateTime(Dun), OlusturmaTarihi = Dun,
        }).ToList();
        _db.Context.Hatirlatmalar.AddRange(liste);
        _db.Context.SaveChanges();
        return liste;
    }

    private void OnayEkle(Hatirlatma h, DateTime planlanan, AktiviteDurumu durum)
    {
        _db.Context.AktiviteKayitlari.Add(new AktiviteKaydi
        {
            Yasli = _yasli, Hatirlatma = h, Tur = AktiviteTuru.HatirlatmaOnayi, Durum = durum, PlanlananZaman = planlanan, KayitZamani = planlanan,
        });
        _db.Context.SaveChanges();
    }

    [Fact]
    public async Task ArtArdaUcuncuKacirilanIlac_AyniTurdaIslenseBileKritikOlur()
    {
        UcOgunIlacEkle();
        _saat.Ayarla(Bugun.AddHours(7));              // dünün üç dozu da kaçırıldı, bugününkü henüz değil

        Assert.Equal(3, await _takip.KacirilanlariIsleAsync());

        var olaylar = Olaylar(OlayTuru.KacirilanHatirlatma).OrderBy(o => o.AktiviteKaydi!.PlanlananZaman).ToList();
        Assert.Equal(new[] { OlaySeviyesi.Yuksek, OlaySeviyesi.Yuksek, OlaySeviyesi.Kritik }, olaylar.Select(o => o.Seviye));
        Assert.Contains("Art arda 3.", olaylar[2].Aciklama);
    }

    [Theory]
    [InlineData(AktiviteDurumu.Tamamlandi, OlaySeviyesi.Yuksek)]   // arada alınan doz sayımı sıfırlar
    [InlineData(AktiviteDurumu.Gecikti, OlaySeviyesi.Yuksek)]      // geç de olsa alındı
    [InlineData(AktiviteDurumu.Atlandi, OlaySeviyesi.Kritik)]      // atlamak da alınmamış dozdur
    public async Task OncekiDozunSonucu_SeviyeyiBelirler(AktiviteDurumu oglenDozu, OlaySeviyesi beklenen)
    {
        var ilaclar = UcOgunIlacEkle();
        var (sabah, ogle, aksam) = (ilaclar[0], ilaclar[1], ilaclar[2]);
        OnayEkle(ogle, Dun.AddHours(14), oglenDozu);
        OnayEkle(aksam, Dun.AddHours(20), AktiviteDurumu.Kacirildi);
        OnayEkle(sabah, Dun.AddHours(8), AktiviteDurumu.Tamamlandi);
        _saat.Ayarla(Bugun.AddHours(10).AddMinutes(30));    // yalnızca bugünün 08:00 dozu yeni kaçırıldı

        Assert.Equal(1, await _takip.KacirilanlariIsleAsync());

        Assert.Equal(beklenen, Olaylar(OlayTuru.KacirilanHatirlatma).Single().Seviye);
    }

    [Fact]
    public async Task YaslininAtladigiUcuncuDoz_KritikOlur()
    {
        var liste = UcOgunIlacEkle();
        OnayEkle(liste[1], Dun.AddHours(14), AktiviteDurumu.Kacirildi);
        OnayEkle(liste[2], Dun.AddHours(20), AktiviteDurumu.Kacirildi);
        _saat.Ayarla(Bugun.AddHours(8).AddMinutes(5));

        await _takip.YanitlaAsync(_yasli.Id, liste[0].Id, Bugun.AddHours(8), alindi: false);

        var olay = Olaylar(OlayTuru.KacirilanHatirlatma).Single();
        Assert.Equal(OlaySeviyesi.Kritik, olay.Seviye);
        Assert.Contains("atlandı. Art arda 3.", olay.Aciklama);
    }

    [Fact]
    public async Task KacirilanRandevular_YukseltilmezOrtaKalir()
    {
        UcOgunIlacEkle(HatirlatmaTuru.Randevu);
        _saat.Ayarla(Bugun.AddHours(7));

        Assert.Equal(3, await _takip.KacirilanlariIsleAsync());
        Assert.All(Olaylar(OlayTuru.KacirilanHatirlatma), o => Assert.Equal(OlaySeviyesi.Orta, o.Seviye));
    }

    // ---------- Kurallar (saf fonksiyonlar) ----------

    [Fact]
    public void ArdisikAlinmayanSayisi_IlkAlinanDozdaDurur()
    {
        AktiviteDurumu?[] enYenidenEskiye = [AktiviteDurumu.Kacirildi, AktiviteDurumu.Atlandi, AktiviteDurumu.Tamamlandi, AktiviteDurumu.Kacirildi];
        Assert.Equal(2, AnomaliKurallari.ArdisikAlinmayanSayisi(enYenidenEskiye));
        Assert.Equal(0, AnomaliKurallari.ArdisikAlinmayanSayisi([]));
    }

    [Theory]
    [InlineData(8, 59, false)]
    [InlineData(9, 0, true)]
    [InlineData(20, 59, true)]
    [InlineData(21, 0, false)]
    public void GunduzMu_SinirlarDogru(int saat, int dakika, bool beklenen) =>
        Assert.Equal(beklenen, AnomaliKurallari.GunduzMu(Bugun.AddHours(saat).AddMinutes(dakika)));
}
