using YasliBakim.Business.Abstract;
using YasliBakim.Business.Kurallar;
using YasliBakim.Business.Raporlama;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;

namespace YasliBakim.Business.Concrete;

public class RaporManager : IRaporService
{
    public const int SayfaBoyutu = 50;
    public const int DisaAktarmaSiniri = 5000;
    // (sayfa − 1) × SayfaBoyutu int'e sığmalı; daha büyük sayfa numarası zaten son sayfaya indirilir.
    public const int EnFazlaSayfa = int.MaxValue / SayfaBoyutu;

    private readonly IYasliRepository _yasliRepository;
    private readonly IGenericRepository<YasliBakici> _yasliBakiciRepository;
    private readonly IAktiviteKaydiRepository _aktiviteRepository;
    private readonly IOlayRepository _olayRepository;
    private readonly IBildirimRepository _bildirimRepository;
    private readonly TimeProvider _saat;

    public RaporManager(IYasliRepository yasliRepository, IGenericRepository<YasliBakici> yasliBakiciRepository,
        IAktiviteKaydiRepository aktiviteRepository, IOlayRepository olayRepository, IBildirimRepository bildirimRepository, TimeProvider saat)
    {
        _yasliRepository = yasliRepository;
        _yasliBakiciRepository = yasliBakiciRepository;
        _aktiviteRepository = aktiviteRepository;
        _olayRepository = olayRepository;
        _bildirimRepository = bildirimRepository;
        _saat = saat;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    private async Task<HashSet<int>?> AtanmisYaslilarAsync(int? bakiciId) =>
        bakiciId is { } b
            ? (await _yasliBakiciRepository.GetAllAsync(yb => yb.BakiciId == b)).Select(yb => yb.YasliId).ToHashSet()
            : null;

    public async Task<List<Yasli>> RaporYaslilariAsync(int? bakiciId)
    {
        var atanmis = await AtanmisYaslilarAsync(bakiciId);
        var yaslilar = atanmis is null ? await _yasliRepository.GetAllAsync() : await _yasliRepository.GetAllAsync(y => atanmis.Contains(y.Id));
        return yaslilar.OrderBy(y => y.Ad).ThenBy(y => y.Soyad).ToList();
    }

    public async Task<BakimRaporu> BakimRaporuAsync(int yasliId, int gun, int? bakiciId)
    {
        // Doğrulama ve yetki, veri okunmadan önce.
        var (bas, bit) = BakimRaporuKurallari.DonemAraligi(gun, Simdi);
        if (bakiciId is { } b && !await _yasliBakiciRepository.AnyAsync(yb => yb.YasliId == yasliId && yb.BakiciId == b))
            throw new UnauthorizedAccessException("Bu yaşlı size atanmış değil.");
        var yasli = await _yasliRepository.GetByIdAsync(yasliId) ?? throw new KeyNotFoundException("Yaşlı bulunamadı.");

        var oncekiBas = bas.AddDays(-gun);
        var kayitlar = await _aktiviteRepository.GetGecmisAsync(yasliId, oncekiBas, bit);
        var onaylar = await _aktiviteRepository.GetYaslininOnaylariAsync(yasliId, oncekiBas, bit);
        var olaylar = await _olayRepository.GetDonemOlaylariAsync(yasliId, oncekiBas, bit);

        return BakimRaporuKurallari.Hesapla(yasliId, $"{yasli.Ad} {yasli.Soyad}", gun, Simdi, kayitlar, onaylar,
            olaylar.Where(o => o.OlusmaZamani >= bas).ToList(), olaylar.Count(o => o.OlusmaZamani < bas));
    }

    public async Task<BildirimSayfasi> BildirimGecmisiAsync(BildirimSorgusu sorgu, int sayfa, int? bakiciId)
    {
        var atanmis = await SorguYetkisiAsync(sorgu, bakiciId);
        // Hafta 13 düzeltmesi: eskiden yalnızca alt sınır vardı; int.MaxValue gibi bir sayfa numarasında çarpım taşıp
        // negatif OFFSET oluyordu (SQL Server 500 veriyordu). Ayrıntı: docs/HataAyiklamaRaporu.md
        sayfa = Math.Clamp(sayfa, 1, EnFazlaSayfa);
        var (kayitlar, toplam) = await _bildirimRepository.GetGecmisAsync(sorgu, atanmis, (sayfa - 1) * SayfaBoyutu, SayfaBoyutu);
        var sayfaSayisi = Math.Max(1, (int)Math.Ceiling(toplam / (double)SayfaBoyutu));
        if (sayfa > sayfaSayisi)
        {
            // Son sayfadan büyük sayfa istendi (ör. süzgeç değişti, eski bağlantı): son sayfa gösterilir.
            sayfa = sayfaSayisi;
            (kayitlar, toplam) = await _bildirimRepository.GetGecmisAsync(sorgu, atanmis, (sayfa - 1) * SayfaBoyutu, SayfaBoyutu);
        }
        return new BildirimSayfasi(kayitlar, toplam, sayfa, sayfaSayisi);
    }

    public async Task<(List<Bildirim> Kayitlar, bool Kesildi)> BildirimleriDisaAktarAsync(BildirimSorgusu sorgu, int? bakiciId)
    {
        var atanmis = await SorguYetkisiAsync(sorgu, bakiciId);
        var (kayitlar, toplam) = await _bildirimRepository.GetGecmisAsync(sorgu, atanmis, 0, DisaAktarmaSiniri);
        return (kayitlar, toplam > DisaAktarmaSiniri);
    }

    private async Task<HashSet<int>?> SorguYetkisiAsync(BildirimSorgusu sorgu, int? bakiciId)
    {
        if (sorgu.Baslangic is { } bas && sorgu.Bitis is { } bit && bit <= bas)
            throw new ArgumentException("Bitiş tarihi başlangıçtan sonra olmalı.");
        var atanmis = await AtanmisYaslilarAsync(bakiciId);
        if (atanmis is not null && sorgu.YasliId is { } y && !atanmis.Contains(y))
            throw new UnauthorizedAccessException("Bu yaşlı size atanmış değil.");
        return atanmis;
    }
}
