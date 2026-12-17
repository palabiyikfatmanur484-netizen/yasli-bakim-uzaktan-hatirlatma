using YasliBakim.Business.Abstract;
using YasliBakim.Business.Kurallar;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Concrete;

public class AnomaliManager : IAnomaliService
{
    private readonly IKullaniciRepository _kullaniciRepository;
    private readonly IAktiviteKaydiRepository _aktiviteRepository;
    private readonly IOlayRepository _olayRepository;
    private readonly TimeProvider _saat;

    public AnomaliManager(IKullaniciRepository kullaniciRepository, IAktiviteKaydiRepository aktiviteRepository,
        IOlayRepository olayRepository, TimeProvider saat)
    {
        _kullaniciRepository = kullaniciRepository;
        _aktiviteRepository = aktiviteRepository;
        _olayRepository = olayRepository;
        _saat = saat;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public async Task<int> SessizlikleriIsleAsync()
    {
        var simdi = Simdi;
        // Gece kontrol yapılmaz; gece biriken sessizlik sabah 09:00'daki ilk turda bildirilir.
        if (!AnomaliKurallari.GunduzMu(simdi))
            return 0;

        // Yalnızca aktif hesabı olan yaşlılar: hesabı olmayan (ya da kapatılmış) yaşlı uygulamaya kayıt bırakamaz,
        // sürekli "sessiz" görünürdü.
        var hesaplar = await _kullaniciRepository.GetAllAsync(k => k.YasliId != null && k.AktifMi);
        if (hesaplar.Count == 0)
            return 0;
        // Girişi de yaşam belirtisi sayılır. Hiç kaydı ve girişi olmayan yaşlıda sessizlik hesabın açıldığı andan başlar.
        var hesapBelirtileri = hesaplar
            .GroupBy(k => k.YasliId!.Value)
            .ToDictionary(g => g.Key, g => g.Max(k => k.SonGirisZamani is { } giris && giris > k.OlusturmaTarihi ? giris : k.OlusturmaTarihi));

        var sonKayitlar = await _aktiviteRepository.GetSonYasamBelirtileriAsync(hesapBelirtileri.Keys.ToList());
        var sonUyarilar = await _olayRepository.GetSonOlayZamanlariAsync(OlayTuru.Sessizlik);

        var sayi = 0;
        foreach (var (yasliId, hesapBelirtisi) in hesapBelirtileri)
        {
            var son = sonKayitlar.TryGetValue(yasliId, out var sonKayit) && sonKayit > hesapBelirtisi ? sonKayit : hesapBelirtisi;
            if (!AnomaliKurallari.SessizlikUyarisiGerekirMi(son, simdi))
                continue;
            // Bu sessizlik dönemi (son belirtiden sonra) zaten bildirildiyse tekrar bildirilmez; bakıcı kapatmış olsa bile.
            // Yaşlı yeniden bir kayıt bırakınca dönem kapanır, bir sonraki uzun sessizlik yeni olay açar.
            if (sonUyarilar.TryGetValue(yasliId, out var sonUyari) && sonUyari >= son)
                continue;

            var saat = (int)(simdi - son).TotalHours;
            await _olayRepository.AddAsync(new Olay
            {
                YasliId = yasliId,
                Tur = OlayTuru.Sessizlik,
                Seviye = OlaySeviyesi.Yuksek,
                Aciklama = $"{saat} saattir yaşlıdan haber yok (son kayıt veya giriş: {son:dd.MM HH:mm}). Aramanız önerilir.",
                OlusmaZamani = simdi,
            });
            sayi++;
        }

        if (sayi > 0)
            await _olayRepository.SaveAsync();
        return sayi;
    }
}
