using YasliBakim.Business.Abstract;
using YasliBakim.Business.Entegrasyon;
using YasliBakim.Business.Kurallar;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Concrete;

public class OlayManager : IOlayService
{
    /// <summary>Bu süre içinde açık bir acil olay varsa yeni basış yeni alarm açmaz (çift basma / alarm yorgunluğu).</summary>
    public static readonly TimeSpan AcilTekrarSuresi = TimeSpan.FromMinutes(5);

    private readonly IOlayRepository _repository;
    private readonly IGenericRepository<YasliBakici> _yasliBakiciRepository;
    // Diğer servislerle aynı saat: olay zamanları hatırlatma/aktivite kayıtlarıyla tutarlı olur ve testte sabitlenebilir.
    private readonly TimeProvider _saat;

    public OlayManager(IOlayRepository repository, IGenericRepository<YasliBakici> yasliBakiciRepository, TimeProvider saat)
    {
        _repository = repository;
        _yasliBakiciRepository = yasliBakiciRepository;
        _saat = saat;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public Task<List<Olay>> AcikOlaylarAsync(int? bakiciId = null, int? yasliId = null, OlayTuru? tur = null, OlaySeviyesi? enAzSeviye = null) =>
        _repository.GetAcikOlaylarAsync(bakiciId, yasliId, tur, enAzSeviye);

    public Task<Olay?> GetirAsync(int id) => _repository.GetByIdAsync(id);

    public async Task<Olay> AcilButonAsync(int yasliId, string? aciklama = null, KonumBilgisi? konum = null)
    {
        // Acil durumda konum "olsa iyi olur" bilgisidir: geçersizse (ör. 0,0 ya da aralık dışı) atılır, alarm yine açılır.
        if (konum is not null && !BildirimKurallari.KonumGecerliMi(konum.Enlem, konum.Boylam))
            konum = null;

        var simdi = Simdi;
        var sinir = simdi - AcilTekrarSuresi;
        var acikAcil = (await _repository.GetAllAsync(o => o.YasliId == yasliId && o.Tur == OlayTuru.AcilButon
                && o.Durum != OlayDurumu.Cozuldu && o.OlusmaZamani >= sinir))
            .MaxBy(o => o.OlusmaZamani);
        if (acikAcil is not null)
        {
            // Yakınlar zaten uyarıldı; aynı alarm tekrar açılmaz. İlk basışta konum alınamamış, ikincide alınmışsa eklenir.
            if (konum is not null && !acikAcil.KonumVarMi)
            {
                KonumYaz(acikAcil, konum);
                await _repository.SaveAsync();
            }
            return acikAcil;
        }

        var olay = new Olay
        {
            YasliId = yasliId,
            Tur = OlayTuru.AcilButon,
            Seviye = OlaySeviyesi.Kritik,
            Aciklama = aciklama ?? "Acil butona basıldı.",
            OlusmaZamani = simdi,
        };
        if (konum is not null)
            KonumYaz(olay, konum);

        // Hafta 9: yaşlıya atanmış her yakın için bir bildirim "giden kutusuna" yazılır. Olayla aynı SaveChanges'ta:
        // ya ikisi birden kaydedilir ya hiçbiri. Gönderimi arka plan servisi yapar; bu istek harici servisi beklemez.
        foreach (var yb in await _yasliBakiciRepository.GetAllAsync(yb => yb.YasliId == yasliId))
            olay.Bildirimler.Add(new Bildirim { BakiciId = yb.BakiciId, SonrakiDenemeZamani = simdi, OlusturmaTarihi = simdi });
        olay.BildirimPlanlandi = true;   // Hafta 11: acilde tercih yok, her yakına gider; planlayıcı bu olayı atlar.

        await _repository.AddAsync(olay);
        await _repository.SaveAsync();
        return olay;
    }

    private static void KonumYaz(Olay olay, KonumBilgisi konum)
    {
        olay.Enlem = konum.Enlem;
        olay.Boylam = konum.Boylam;
        olay.KonumDogrulugu = konum.Dogruluk is > 0 ? konum.Dogruluk : null;
    }

    public async Task GorulduIsaretleAsync(int olayId, int bakiciId)
    {
        var olay = await YetkiliOlayGetirAsync(olayId, bakiciId);
        if (olay.Durum == OlayDurumu.Cozuldu)
            throw new InvalidOperationException("Çözülmüş olay tekrar açılamaz.");

        olay.Durum = OlayDurumu.Goruldu;
        olay.IlgilenenBakiciId = bakiciId;
        IlkTepkiyiYaz(olay, Simdi);
        await _repository.SaveAsync();
    }

    public async Task CozulduIsaretleAsync(int olayId, int bakiciId)
    {
        var olay = await YetkiliOlayGetirAsync(olayId, bakiciId);
        if (olay.Durum == OlayDurumu.Cozuldu)
            throw new InvalidOperationException("Bu olay zaten çözüldü.");

        Coz(olay, bakiciId, Simdi);
        await _repository.SaveAsync();
    }

    public async Task<int> TopluCozAsync(IReadOnlyCollection<int> olayIdler, int bakiciId)
    {
        var idler = olayIdler.Distinct().ToList();
        if (idler.Count == 0)
            throw new ArgumentException("Kapatılacak olay seçilmedi.");
        if (idler.Count > AnomaliKurallari.TopluKapatmaSiniri)
            throw new ArgumentException($"Tek seferde en fazla {AnomaliKurallari.TopluKapatmaSiniri} olay kapatılabilir.");

        var olaylar = await _repository.GetAllAsync(o => idler.Contains(o.Id));
        if (olaylar.Count != idler.Count)
            throw new KeyNotFoundException("Seçilen olaylardan bazıları bulunamadı.");

        // Sahiplik her olay için ayrı ayrı: formdaki listeye başka bakıcının olayı eklenmişse işlemin tamamı reddedilir.
        var atanmisYaslilar = (await _yasliBakiciRepository.GetAllAsync(yb => yb.BakiciId == bakiciId))
            .Select(yb => yb.YasliId).ToHashSet();
        if (olaylar.Any(o => !atanmisYaslilar.Contains(o.YasliId)))
            throw new UnauthorizedAccessException("Seçilen olaylardan en az biri size atanmış bir yaşlıya ait değil.");

        var simdi = Simdi;
        // Bu arada başka bir bakıcının kapattığı olay hata sayılmaz, atlanır (iki yakın aynı listeye bakıyor olabilir).
        var kapatilacaklar = olaylar.Where(o => o.Durum != OlayDurumu.Cozuldu).ToList();
        foreach (var olay in kapatilacaklar)
            Coz(olay, bakiciId, simdi);

        // Hepsi tek SaveChanges ile (tek transaction) yazılır.
        await _repository.SaveAsync();
        return kapatilacaklar.Count;
    }

    private static void Coz(Olay olay, int bakiciId, DateTime simdi)
    {
        olay.Durum = OlayDurumu.Cozuldu;
        // "Görüldü" denmeden doğrudan çözülürse ilgilenen kişi çözen bakıcıdır.
        olay.IlgilenenBakiciId ??= bakiciId;
        // CK_Olay_Cozulme: çözülme zamanı oluşma zamanından önce olamaz (saat farkına karşı).
        olay.CozulmeZamani = simdi < olay.OlusmaZamani ? olay.OlusmaZamani : simdi;
        IlkTepkiyiYaz(olay, simdi);
    }

    // Hafta 12: tepki süresi raporu için ilk tepki anı. İkinci yakının "Gördüm"ü ilk tepkiyi değiştirmez.
    // CK_Olay_Gorulme: oluşma zamanından önce olamaz (saat farkına karşı).
    private static void IlkTepkiyiYaz(Olay olay, DateTime simdi) =>
        olay.GorulmeZamani ??= simdi < olay.OlusmaZamani ? olay.OlusmaZamani : simdi;

    public async Task SilAsync(int id)
    {
        _repository.Delete(await OlayGetirAsync(id));
        await _repository.SaveAsync();
    }

    // Sahiplik: bakıcı yalnızca kendisine atanmış yaşlının olayıyla ilgilenebilir (sayfa da kontrol eder, servis de).
    private async Task<Olay> YetkiliOlayGetirAsync(int olayId, int bakiciId)
    {
        var olay = await OlayGetirAsync(olayId);
        if (!await _yasliBakiciRepository.AnyAsync(yb => yb.YasliId == olay.YasliId && yb.BakiciId == bakiciId))
            throw new UnauthorizedAccessException("Bu olay size atanmış bir yaşlıya ait değil.");
        return olay;
    }

    private async Task<Olay> OlayGetirAsync(int id) =>
        await _repository.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Olay bulunamadı (Id={id}).");
}
