using YasliBakim.Business.Abstract;
using YasliBakim.Business.Kurallar;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;

namespace YasliBakim.Business.Concrete;

public class YakinPaneliManager : IYakinPaneliService
{
    private readonly IYasliRepository _yasliRepository;
    private readonly IGenericRepository<YasliBakici> _yasliBakiciRepository;
    private readonly IOlayRepository _olayRepository;
    private readonly IAktiviteKaydiRepository _aktiviteRepository;
    private readonly IAktiviteAnaliziRepository _analizRepository;
    private readonly TimeProvider _saat;

    public YakinPaneliManager(IYasliRepository yasliRepository, IGenericRepository<YasliBakici> yasliBakiciRepository,
        IOlayRepository olayRepository, IAktiviteKaydiRepository aktiviteRepository, IAktiviteAnaliziRepository analizRepository,
        TimeProvider saat)
    {
        _yasliRepository = yasliRepository;
        _yasliBakiciRepository = yasliBakiciRepository;
        _olayRepository = olayRepository;
        _aktiviteRepository = aktiviteRepository;
        _analizRepository = analizRepository;
        _saat = saat;
    }

    public async Task<List<YasliDurumKarti>> KartlariGetirAsync(int? bakiciId)
    {
        var simdi = _saat.GetLocalNow().DateTime;
        List<Yasli> yaslilar;
        if (bakiciId is { } b)
        {
            var atanmis = (await _yasliBakiciRepository.GetAllAsync(yb => yb.BakiciId == b)).Select(yb => yb.YasliId).ToHashSet();
            yaslilar = await _yasliRepository.GetAllAsync(y => atanmis.Contains(y.Id));
        }
        else
        {
            yaslilar = await _yasliRepository.GetAllAsync();
        }

        var idler = yaslilar.Select(y => y.Id).ToList();
        var olaylar = (await _olayRepository.GetAcikOlayOzetiAsync(bakiciId)).ToDictionary(o => o.YasliId);
        var belirtiler = await _aktiviteRepository.GetSonYasamBelirtileriAsync(idler);
        var analizler = (await _analizRepository.GetSonAnalizlerAsync(idler)).ToDictionary(a => a.YasliId);

        return yaslilar
            .Select(y =>
            {
                var o = olaylar.GetValueOrDefault(y.Id);
                DateTime? belirti = belirtiler.TryGetValue(y.Id, out var t) ? t : null;
                var analiz = analizler.GetValueOrDefault(y.Id)?.SonucDuzeyi;
                return new YasliDurumKarti(y, YakinPaneliKurallari.GenelDurum(o, belirti, analiz, simdi),
                    o?.Sayi ?? 0, o?.EnYuksekSeviye, o?.AcilVar ?? false, belirti, analiz);
            })
            .OrderByDescending(k => k.Durum).ThenBy(k => k.Yasli.Ad).ThenBy(k => k.Yasli.Soyad)
            .ToList();
    }

    public async Task<OlayRozeti> RozetGetirAsync(int? bakiciId)
    {
        var ozet = await _olayRepository.GetAcikOlayOzetiAsync(bakiciId);
        return new OlayRozeti(ozet.Sum(o => o.Sayi), ozet.Any(o => o.AcilVar));
    }
}
