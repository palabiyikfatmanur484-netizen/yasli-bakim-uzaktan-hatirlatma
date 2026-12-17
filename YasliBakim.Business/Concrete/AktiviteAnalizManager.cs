using Microsoft.Extensions.Logging;
using YasliBakim.Business.Abstract;
using YasliBakim.Business.Kurallar;
using YasliBakim.Business.YapayZeka;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Concrete;

public class AktiviteAnalizManager : IAktiviteAnalizService
{
    private readonly IAktiviteAnaliziRepository _analizRepository;
    private readonly IAktiviteKaydiRepository _aktiviteRepository;
    private readonly IOlayRepository _olayRepository;
    private readonly IYasliRepository _yasliRepository;
    private readonly IGenericRepository<YasliBakici> _yasliBakiciRepository;
    private readonly IYapayZekaAnalizcisi _yapayZeka;
    private readonly TimeProvider _saat;
    private readonly ILogger<AktiviteAnalizManager> _logger;

    public AktiviteAnalizManager(IAktiviteAnaliziRepository analizRepository, IAktiviteKaydiRepository aktiviteRepository,
        IOlayRepository olayRepository, IYasliRepository yasliRepository, IGenericRepository<YasliBakici> yasliBakiciRepository,
        IYapayZekaAnalizcisi yapayZeka, TimeProvider saat, ILogger<AktiviteAnalizManager> logger)
    {
        _analizRepository = analizRepository;
        _aktiviteRepository = aktiviteRepository;
        _olayRepository = olayRepository;
        _yasliRepository = yasliRepository;
        _yasliBakiciRepository = yasliBakiciRepository;
        _yapayZeka = yapayZeka;
        _saat = saat;
        _logger = logger;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public async Task<AktiviteAnalizi> AnalizEtAsync(int yasliId, int? bakiciId = null, CancellationToken iptal = default)
    {
        if (bakiciId is { } b && !await _yasliBakiciRepository.AnyAsync(yb => yb.YasliId == yasliId && yb.BakiciId == b))
            throw new UnauthorizedAccessException("Bu yaşlı size atanmış değil.");
        if (await _yasliRepository.GetByIdAsync(yasliId) is null)
            throw new KeyNotFoundException("Yaşlı bulunamadı.");

        var analiz = await AnalizYapAsync(yasliId, iptal);
        await _analizRepository.SaveAsync();
        return analiz;
    }

    public async Task<int> OtomatikAnalizEtAsync(CancellationToken iptal = default)
    {
        var simdi = Simdi;
        var sonAnalizler = await _analizRepository.GetSonAnalizZamanlariAsync();
        var yasliIdler = (await _yasliRepository.GetAllAsync()).Select(y => y.Id)
            .Where(id => !sonAnalizler.TryGetValue(id, out var son) || simdi - son >= AktiviteAnalizKurallari.AnalizAraligi)
            .OrderBy(id => sonAnalizler.GetValueOrDefault(id, DateTime.MinValue))
            .Take(AktiviteAnalizKurallari.TurBasinaEnFazla)
            .ToList();

        var sayi = 0;
        foreach (var yasliId in yasliIdler)
        {
            iptal.ThrowIfCancellationRequested();
            await AnalizYapAsync(yasliId, iptal);
            // Her analizden sonra kaydedilir: model yavaşsa ya da uygulama kapanırsa yapılanlar kaybolmaz.
            await _analizRepository.SaveAsync();
            sayi++;
        }
        return sayi;
    }

    public async Task<List<AnalizSatiri>> SonAnalizlerAsync(int? bakiciId)
    {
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

        var analizler = (await _analizRepository.GetSonAnalizlerAsync(yaslilar.Select(y => y.Id).ToList()))
            .ToDictionary(a => a.YasliId);
        return yaslilar
            .Select(y => new AnalizSatiri(y, analizler.GetValueOrDefault(y.Id)))
            .OrderByDescending(s => s.SonAnaliz?.SonucDuzeyi ?? RiskDuzeyi.Yok)
            .ThenBy(s => s.Yasli.Ad).ThenBy(s => s.Yasli.Soyad)
            .ToList();
    }

    // Analizi hesaplar ve (gerekirse olayla birlikte) ekler; kaydetmeyi çağıran yapar.
    private async Task<AktiviteAnalizi> AnalizYapAsync(int yasliId, CancellationToken iptal)
    {
        var simdi = Simdi;
        var bas = simdi.AddDays(-2 * AktiviteAnalizKurallari.DonemGun);
        var kayitlar = await _aktiviteRepository.GetGecmisAsync(yasliId, bas, simdi);
        var onaylar = await _aktiviteRepository.GetYaslininOnaylariAsync(yasliId, bas, simdi);

        var ozet = AktiviteAnalizKurallari.OzetCikar(kayitlar, onaylar, simdi);
        var kural = AktiviteAnalizKurallari.KuralUygula(ozet);

        var analiz = new AktiviteAnalizi
        {
            YasliId = yasliId,
            AnalizZamani = simdi,
            DonemBaslangic = bas,
            DonemBitis = simdi,
            KuralDuzeyi = kural.Duzey,
            SonucDuzeyi = kural.Duzey,
            Kaynak = AnalizKaynagi.Kural,
            OzetJson = AktiviteAnalizKurallari.OzetJson(ozet),
        };
        var gerekceler = kural.Sinyaller.Select(s => s.Aciklama).ToList();
        string? oneri = null;

        // Veri yetersizse model çağrılmaz: az veriyle verilen karar yanlış alarma yol açar, maliyeti de boşa harcar.
        if (kural.VeriYeterli && _yapayZeka.Etkin)
        {
            var istek = AktiviteAnalizKurallari.IstemOlustur(ozet, kural);
            YapayZekaYaniti yanit;
            try
            {
                yanit = await _yapayZeka.AnalizEtAsync(istek, iptal);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                // İstemci istisna fırlatmamalı; fırlatırsa da analiz kuralla tamamlanır.
                yanit = YapayZekaYaniti.Hatali($"Beklenmeyen hata: {ex.GetType().Name}");
            }

            analiz.Model = yanit.Model;
            analiz.YapayZekaYaniti = yanit.Metin is null ? null : AktiviteAnalizKurallari.Kisalt(yanit.Metin, AktiviteAnalizKurallari.EnUzunHamYanit);

            var dogrulama = yanit.Basarili
                ? AktiviteAnalizKurallari.YanitiDogrula(yanit.Metin, ozet)
                : DogrulamaSonucu.Gecersiz(yanit.Hata ?? "Yanıt alınamadı.");

            if (dogrulama is { Gecerli: true, Karar: { } karar })
            {
                analiz.Kaynak = AnalizKaynagi.YapayZeka;
                analiz.YapayZekaDuzeyi = karar.Duzey;
                analiz.SonucDuzeyi = AktiviteAnalizKurallari.SonDuzey(kural.Duzey, karar.Duzey);
                // Modelin gerekçeleri gösterilir; kural sinyalleri, model değinmediyse yine de eklenir (gizlenemez).
                gerekceler = karar.Gerekceler.Select(g => g.Aciklama)
                    .Concat(kural.Sinyaller.Where(s => s.Duzey >= RiskDuzeyi.Orta && karar.Gerekceler.All(g => g.Alan != s.Alan)).Select(s => s.Aciklama))
                    .ToList();
                oneri = karar.Oneri;
            }
            else
            {
                analiz.Kaynak = AnalizKaynagi.YedekKural;
                analiz.Hata = AktiviteAnalizKurallari.Kisalt(dogrulama.Hata ?? "Geçersiz yanıt.", 500);
                _logger.LogWarning("Yaşlı {YasliId} için yapay zekâ yanıtı kullanılamadı: {Hata}", yasliId, analiz.Hata);
            }
        }

        analiz.Gerekceler = gerekceler.Count == 0 ? null : AktiviteAnalizKurallari.Kisalt(string.Join("\n", gerekceler), 2000);
        analiz.Oneri = oneri is null ? null : AktiviteAnalizKurallari.Kisalt(oneri, 500);

        if (AktiviteAnalizKurallari.OlayGerekirMi(analiz.SonucDuzeyi))
        {
            var sonOlaylar = await _olayRepository.GetSonOlayZamanlariAsync(OlayTuru.AktiviteOruntusu);
            if (!sonOlaylar.TryGetValue(yasliId, out var sonOlay) || simdi - sonOlay >= AktiviteAnalizKurallari.OlayTekrarSuresi)
            {
                var aciklama = $"Son 7 gün önceki haftadan farklı ({analiz.Kaynak.GorunenAd()}): " + string.Join(" ", gerekceler)
                               + (analiz.Oneri is null ? "" : " Öneri: " + analiz.Oneri);
                var olay = new Olay
                {
                    YasliId = yasliId,
                    Tur = OlayTuru.AktiviteOruntusu,
                    Seviye = AktiviteAnalizKurallari.OlaySeviyesi(analiz.SonucDuzeyi),
                    Aciklama = AktiviteAnalizKurallari.Kisalt(aciklama, 500),
                    OlusmaZamani = simdi,
                };
                await _olayRepository.AddAsync(olay);
                analiz.Olay = olay;
            }
        }

        await _analizRepository.AddAsync(analiz);
        return analiz;
    }
}
