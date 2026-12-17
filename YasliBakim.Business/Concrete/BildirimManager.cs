using Microsoft.Extensions.Logging;
using YasliBakim.Business.Abstract;
using YasliBakim.Business.Entegrasyon;
using YasliBakim.Business.Kurallar;
using YasliBakim.DataAccess.Abstract;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Concrete;

public class BildirimManager : IBildirimService
{
    private readonly IBildirimRepository _repository;
    private readonly IBakiciRepository _bakiciRepository;
    private readonly IBildirimKanali _kanal;
    private readonly IKonumServisi _konum;
    private readonly TimeProvider _saat;
    private readonly ILogger<BildirimManager> _logger;

    public BildirimManager(IBildirimRepository repository, IBakiciRepository bakiciRepository, IBildirimKanali kanal,
        IKonumServisi konum, TimeProvider saat, ILogger<BildirimManager> logger)
    {
        _repository = repository;
        _bakiciRepository = bakiciRepository;
        _kanal = kanal;
        _konum = konum;
        _saat = saat;
        _logger = logger;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public async Task<int> BekleyenleriGonderAsync(CancellationToken iptal = default)
    {
        var bekleyenler = await _repository.GetGonderilecekAsync(Simdi, BildirimKurallari.TurBasinaEnFazla);
        // Aynı olayın adresi bu turda bir kez sorulur (üç yakına gidecek bildirim için üç istek atılmaz).
        var adresSorulanOlaylar = new HashSet<int>();

        foreach (var b in bekleyenler)
        {
            iptal.ThrowIfCancellationRequested();

            // Adres, bildirim gönderilmese de bulunur: Genel Bakış'ta da gösteriliyor.
            var olay = b.Olay;
            if (olay.KonumVarMi && olay.Adres is null && adresSorulanOlaylar.Add(olay.Id))
                olay.Adres = await _konum.AdresBulAsync(olay.Enlem!.Value, olay.Boylam!.Value, iptal);

            if (b.Bakici is null || !BildirimKurallari.KonuGecerliMi(b.Bakici.BildirimKonusu))
            {
                b.Durum = BildirimDurumu.Atlandi;
                b.Hata = "Alıcının bildirim konusu tanımlı değil.";
                await _repository.SaveAsync();
                continue;
            }

            var sonuc = await _kanal.GonderAsync(BildirimKurallari.MesajOlustur(olay, b.Bakici.BildirimKonusu!), iptal);
            SonucuIsle(b, sonuc);
            // Her gönderimden sonra kaydedilir: tur yarıda kesilirse gönderilmiş bildirim tekrar gönderilmez.
            await _repository.SaveAsync();
        }
        return bekleyenler.Count;
    }

    private void SonucuIsle(Bildirim b, GonderimSonucu sonuc)
    {
        var simdi = Simdi;
        b.DenemeSayisi++;
        if (sonuc.Basarili)
        {
            b.Durum = BildirimDurumu.Gonderildi;
            b.GonderimZamani = simdi;
            b.HariciId = sonuc.HariciId;
            b.Hata = null;
            return;
        }

        b.Hata = Kisalt(sonuc.Hata);
        if (sonuc.TekrarDenenebilir && b.DenemeSayisi < BildirimKurallari.EnFazlaDeneme)
        {
            // Servis "şu kadar bekle" dediyse (429 Retry-After) ona uyulur; yoksa katlanarak artan bekleme.
            b.SonrakiDenemeZamani = simdi + (sonuc.BeklemeSuresi ?? BildirimKurallari.BeklemeSuresi(b.DenemeSayisi));
            _logger.LogWarning("Bildirim {Id} gönderilemedi ({Hata}); {Zaman} tekrar denenecek.", b.Id, b.Hata, b.SonrakiDenemeZamani);
        }
        else
        {
            b.Durum = BildirimDurumu.Basarisiz;
            _logger.LogError("Bildirim {Id} gönderilemedi, vazgeçildi ({Deneme}. deneme): {Hata}", b.Id, b.DenemeSayisi, b.Hata);
        }
    }

    public async Task<string?> KonuGetirAsync(int bakiciId) => (await BakiciGetirAsync(bakiciId)).BildirimKonusu;

    public async Task KonuGuncelleAsync(int bakiciId, string? konu)
    {
        konu = string.IsNullOrWhiteSpace(konu) ? null : konu.Trim();
        if (konu is not null && !BildirimKurallari.KonuGecerliMi(konu))
            throw new ArgumentException("Konu adı 8–64 karakter olmalı ve yalnızca harf, rakam, - ve _ içermeli.");

        var bakici = await BakiciGetirAsync(bakiciId);
        bakici.BildirimKonusu = konu;
        await _bakiciRepository.SaveAsync();
    }

    public async Task<GonderimSonucu> TestGonderAsync(int bakiciId, CancellationToken iptal = default)
    {
        var bakici = await BakiciGetirAsync(bakiciId);
        if (!BildirimKurallari.KonuGecerliMi(bakici.BildirimKonusu))
            return GonderimSonucu.Kalici("Önce bir bildirim konusu kaydedin.");

        return await _kanal.GonderAsync(new BildirimMesaji(bakici.BildirimKonusu!, "Yaşlı Bakım: test bildirimi",
            $"Merhaba {bakici.Ad}, bildirimler bu cihaza ulaşıyor ({Simdi:dd.MM.yyyy HH:mm}).", 3, null, ["white_check_mark"]), iptal);
    }

    private async Task<Bakici> BakiciGetirAsync(int bakiciId) =>
        await _bakiciRepository.GetByIdAsync(bakiciId) ?? throw new KeyNotFoundException($"Bakıcı bulunamadı (Id={bakiciId}).");

    private static string? Kisalt(string? metin) => metin is { Length: > 500 } ? metin[..497] + "..." : metin;
}
