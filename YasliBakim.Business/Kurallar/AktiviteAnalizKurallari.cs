using System.Text.Json;
using System.Text.RegularExpressions;
using YasliBakim.Business.YapayZeka;
using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Kurallar;

/// <summary>
/// Aktivite anomali tespiti (Hafta 10, yapay zekâ bileşeni). Dört adım, hepsi saf fonksiyon (test edilebilir):
/// 1) OzetCikar: kayıtlardan anonim sayısal özet,  2) KuralUygula: sabit eşiklerle sinyaller (yedek ve alt sınır),
/// 3) IstemOlustur: modele gidecek istem,          4) YanitiDogrula + SonDuzey: model çıktısının denetimi ve birleştirme.
/// </summary>
public static class AktiviteAnalizKurallari
{
    // --- Dönem ve sıklık ---

    public const int DonemGun = 7;                                    // son 7 gün, önceki 7 günle karşılaştırılır
    public static readonly TimeSpan AnalizAraligi = TimeSpan.FromHours(24);  // bir yaşlı en çok günde bir kez otomatik analiz edilir
    public const int TurBasinaEnFazla = 20;                           // bir turda en çok bu kadar yaşlı (model çağrısı maliyeti)
    public static readonly TimeSpan OlayTekrarSuresi = TimeSpan.FromDays(7);   // aynı yaşlıya 7 gün içinde ikinci örüntü olayı açılmaz

    // Karşılaştırma için son dönemde en az bu kadar günde kayıt olmalı. Altında model çağrılmaz, "veri yetersiz" denir.
    public const int EnAzKayitliGun = 3;

    // --- Kural eşikleri (sinyal) ---

    public const int EnAzDozKarsilastirma = 4;          // iki dönemde de en az 4 doz yoksa uyum yüzdesi karşılaştırılmaz
    public const double UyumDususOrta = 15;             // yüzde puan
    public const double UyumDususYuksek = 30;
    public const double UyumAltSiniri = 50;             // son dönem uyumu %50'nin altındaysa (önceki ne olursa olsun) Orta
    public const int EnAzDurumKarsilastirma = 2;        // ruh hali / ağrı ortalaması için dönem başına en az 2 bildirim
    public const double AgriArtisOrta = 2;
    public const double AgriArtisYuksek = 3;
    public const double RuhHaliArtisDusuk = 1.0;        // 1 çok iyi … 5 çok kötü: artış kötüleşmedir
    public const double RuhHaliArtisOrta = 1.5;
    public const int EnAzAktiviteDakika = 60;           // önceki dönem bundan azsa aktivite düşüşüne bakılmaz
    public const double AktiviteOraniDusuk = 0.6;       // son/önceki ≤ 0,6 → Düşük
    public const double AktiviteOraniOrta = 0.4;        // son/önceki ≤ 0,4 → Orta
    public const int EnAzDurumBildirimi = 4;            // önceki dönemde en az 4 bildirim varken yarıdan aza inerse Düşük
    public const int YuksekIcinOrtaSinyal = 3;          // 3 ayrı ölçüde Orta sinyal birlikte → Yüksek

    // Gerekçe alanları: istemde, JSON şemasında ve doğrulamada aynı sözlük.
    public static readonly IReadOnlyList<string> Alanlar = ["ilac_uyumu", "agri", "ruh_hali", "aktivite", "durum_bildirimi", "veri_eksikligi"];
    private static readonly Dictionary<string, RiskDuzeyi> DuzeyAdlari = new()
    {
        ["yok"] = RiskDuzeyi.Yok, ["dusuk"] = RiskDuzeyi.Dusuk, ["orta"] = RiskDuzeyi.Orta, ["yuksek"] = RiskDuzeyi.Yuksek,
    };

    public const int EnFazlaGerekce = 5;
    public const int EnUzunMetin = 300;
    public const int EnUzunHamYanit = 4000;

    // ---------------------------------------------------------------- 1) Özet

    /// <summary>
    /// kayitlar: [simdi-14g, simdi) aralığındaki tüm kayıtlar (KayitZamani'na göre);
    /// onaylar: aynı aralıkta planlanan hatırlatma onayları (PlanlananZaman'a göre, Hatirlatma dahil).
    /// </summary>
    public static AktiviteOzeti OzetCikar(IEnumerable<AktiviteKaydi> kayitlar, IEnumerable<AktiviteKaydi> onaylar, DateTime simdi)
    {
        var sinir = simdi.AddDays(-DonemGun);
        var bas = simdi.AddDays(-2 * DonemGun);
        var kayitListesi = kayitlar.ToList();
        var onayListesi = onaylar.ToList();
        return new AktiviteOzeti(
            Son: DonemOzetle(kayitListesi, onayListesi, sinir, simdi),
            Onceki: DonemOzetle(kayitListesi, onayListesi, bas, sinir));
    }

    private static DonemOzeti DonemOzetle(List<AktiviteKaydi> kayitlar, List<AktiviteKaydi> onaylar, DateTime bas, DateTime bit)
    {
        var donemKayitlari = kayitlar.Where(k => k.KayitZamani >= bas && k.KayitZamani < bit).ToList();
        // Sistemin yazdığı "Kaçırıldı" kaydı yaşlının bir şey yaptığını göstermez; kayıtlı gün sayısına girmez.
        var kayitliGun = donemKayitlari.Where(AnomaliKurallari.YasamBelirtisiMi)
            .Select(k => DateOnly.FromDateTime(k.KayitZamani)).Distinct().Count();

        var dozlar = onaylar.Where(o => o.PlanlananZaman >= bas && o.PlanlananZaman < bit && o.Hatirlatma?.Tur == HatirlatmaTuru.Ilac).ToList();
        var alinan = dozlar.Count(d => d.Durum is AktiviteDurumu.Tamamlandi or AktiviteDurumu.Gecikti);
        double? uyum = dozlar.Count == 0 ? null : Math.Round(100.0 * alinan / dozlar.Count, 1);

        var durumlar = donemKayitlari.Where(k => k.Tur == AktiviteTuru.GunlukDurum).ToList();
        var ruhHalleri = durumlar.Where(d => d.RuhHali is not null).Select(d => (double)(int)d.RuhHali!.Value).ToList();
        var agrilar = durumlar.Where(d => d.AgriSeviyesi is not null).Select(d => d.AgriSeviyesi!.Value).ToList();

        var aktiviteler = donemKayitlari.Where(k => k.Tur == AktiviteTuru.Aktivite).ToList();

        return new DonemOzeti(
            KayitliGun: kayitliGun,
            PlanlananDoz: dozlar.Count,
            AlinanDoz: alinan,
            AtlananDoz: dozlar.Count(d => d.Durum == AktiviteDurumu.Atlandi),
            KacirilanDoz: dozlar.Count(d => d.Durum == AktiviteDurumu.Kacirildi),
            IlacUyumuYuzde: uyum,
            DurumBildirimi: durumlar.Count,
            OrtRuhHali: ruhHalleri.Count == 0 ? null : Math.Round(ruhHalleri.Average(), 2),
            OrtAgri: agrilar.Count == 0 ? null : Math.Round(agrilar.Average(), 2),
            EnYuksekAgri: agrilar.Count == 0 ? null : agrilar.Max(),
            AktiviteDakika: aktiviteler.Sum(a => a.SureDakika ?? 0),
            AktiviteSayisi: aktiviteler.Count);
    }

    // ---------------------------------------------------------------- 2) Kural

    public static KuralSonucu KuralUygula(AktiviteOzeti ozet)
    {
        var son = ozet.Son;
        var onceki = ozet.Onceki;
        if (son.KayitliGun < EnAzKayitliGun)
            return new KuralSonucu(RiskDuzeyi.Yok,
                [new KuralSinyali("veri_eksikligi", RiskDuzeyi.Yok, $"Son 7 günde yalnızca {son.KayitliGun} günde kayıt var; karşılaştırma için en az {EnAzKayitliGun} gün gerekir.")],
                VeriYeterli: false);

        var sinyaller = new List<KuralSinyali>();

        // İlaç uyumu
        if (son.IlacUyumuYuzde is { } sonUyum)
        {
            if (onceki.IlacUyumuYuzde is { } oncekiUyum && son.PlanlananDoz >= EnAzDozKarsilastirma && onceki.PlanlananDoz >= EnAzDozKarsilastirma)
            {
                var dusus = oncekiUyum - sonUyum;
                if (dusus >= UyumDususYuksek)
                    sinyaller.Add(new("ilac_uyumu", RiskDuzeyi.Yuksek, $"İlaç uyumu %{oncekiUyum:0.#} → %{sonUyum:0.#} ({dusus:0.#} puan düşüş)."));
                else if (dusus >= UyumDususOrta)
                    sinyaller.Add(new("ilac_uyumu", RiskDuzeyi.Orta, $"İlaç uyumu %{oncekiUyum:0.#} → %{sonUyum:0.#} ({dusus:0.#} puan düşüş)."));
            }
            if (!sinyaller.Any(s => s.Alan == "ilac_uyumu") && son.PlanlananDoz >= EnAzDozKarsilastirma && sonUyum < UyumAltSiniri)
                sinyaller.Add(new("ilac_uyumu", RiskDuzeyi.Orta, $"Son 7 günde ilaç uyumu %{sonUyum:0.#} ({son.PlanlananDoz} dozdan {son.AlinanDoz} alındı)."));
        }

        // Ağrı ve ruh hali: iki dönemde de yeterli bildirim varsa
        if (son.DurumBildirimi >= EnAzDurumKarsilastirma && onceki.DurumBildirimi >= EnAzDurumKarsilastirma)
        {
            if (son.OrtAgri is { } sonAgri && onceki.OrtAgri is { } oncekiAgri)
            {
                var artis = sonAgri - oncekiAgri;
                if (artis >= AgriArtisYuksek)
                    sinyaller.Add(new("agri", RiskDuzeyi.Yuksek, $"Ortalama ağrı {oncekiAgri:0.#} → {sonAgri:0.#}."));
                else if (artis >= AgriArtisOrta)
                    sinyaller.Add(new("agri", RiskDuzeyi.Orta, $"Ortalama ağrı {oncekiAgri:0.#} → {sonAgri:0.#}."));
            }
            if (son.OrtRuhHali is { } sonRuh && onceki.OrtRuhHali is { } oncekiRuh)
            {
                var artis = sonRuh - oncekiRuh;
                if (artis >= RuhHaliArtisOrta)
                    sinyaller.Add(new("ruh_hali", RiskDuzeyi.Orta, $"Ruh hali ortalaması {oncekiRuh:0.#} → {sonRuh:0.#} (5 en kötü)."));
                else if (artis >= RuhHaliArtisDusuk)
                    sinyaller.Add(new("ruh_hali", RiskDuzeyi.Dusuk, $"Ruh hali ortalaması {oncekiRuh:0.#} → {sonRuh:0.#} (5 en kötü)."));
            }
        }

        // Aktivite süresi
        if (onceki.AktiviteDakika >= EnAzAktiviteDakika)
        {
            var oran = (double)son.AktiviteDakika / onceki.AktiviteDakika;
            if (oran <= AktiviteOraniOrta)
                sinyaller.Add(new("aktivite", RiskDuzeyi.Orta, $"Aktivite süresi {onceki.AktiviteDakika} dk → {son.AktiviteDakika} dk."));
            else if (oran <= AktiviteOraniDusuk)
                sinyaller.Add(new("aktivite", RiskDuzeyi.Dusuk, $"Aktivite süresi {onceki.AktiviteDakika} dk → {son.AktiviteDakika} dk."));
        }

        // Durum bildirme sıklığı
        if (onceki.DurumBildirimi >= EnAzDurumBildirimi && son.DurumBildirimi * 2 < onceki.DurumBildirimi)
            sinyaller.Add(new("durum_bildirimi", RiskDuzeyi.Dusuk, $"Günlük durum bildirimi {onceki.DurumBildirimi} → {son.DurumBildirimi}."));

        var duzey = sinyaller.Count == 0 ? RiskDuzeyi.Yok : sinyaller.Max(s => s.Duzey);
        // Birden çok ölçüde aynı anda belirgin kötüleşme tek tek sinyallerden daha anlamlıdır.
        if (sinyaller.Count(s => s.Duzey >= RiskDuzeyi.Orta) >= YuksekIcinOrtaSinyal)
            duzey = RiskDuzeyi.Yuksek;
        return new KuralSonucu(duzey, sinyaller, VeriYeterli: true);
    }

    // ---------------------------------------------------------------- 3) İstem

    public const string SistemIstemi = """
        Bir uzaktan bakım uygulamasında, evinde yalnız yaşayan bir yaşlının kayıt özetini inceliyorsun.
        Görevin: son 7 günü önceki 7 günle karşılaştırıp yakınlarının dikkat etmesi gereken bir değişiklik olup olmadığına karar vermek.
        Bu bir erken uyarıdır; tıbbi değerlendirme değildir. Kararın bir bakıcı panelinde gerekçeleriyle gösterilecek.

        Veri:
        - "son_7_gun" ve "onceki_7_gun" aynı ölçüleri içerir.
        - ort_ruh_hali 1 (çok iyi) ile 5 (çok kötü) arasındadır: değerin artması kötüleşmedir. ort_agri 0–10 arasıdır.
        - null, o dönemde o ölçü için kayıt olmadığı anlamına gelir. null'ı sıfır ya da kötüleşme olarak yorumlama.
        - kayitli_gun, yaşlının kendisinin ya da bakıcısının kayıt bıraktığı gün sayısıdır (0–7).
        - "kural_sinyalleri" sabit eşiklerle bulunmuş değişikliklerdir. Dikkate al ama yalnızca tekrarlama: birlikte ne anlattıklarını değerlendir.

        Düzeyler:
        - yok: belirgin değişiklik yok.
        - dusuk: tek bir ölçüde hafif değişiklik; izlemek yeterli.
        - orta: tek ölçüde belirgin ya da birkaç ölçüde birlikte kötüleşme; yakının yaşlıyı araması uygun.
        - yuksek: birden çok ölçüde belirgin ve birlikte kötüleşme; aynı gün ilgilenilmeli.
        Küçük sayılardan doğan büyük yüzde farkları (ör. 2 dozdan 1'i) ya da tek ölçüdeki hafif dalgalanma tek başına orta veya yuksek gerekçesi değildir.

        Yanıt:
        - Her gerekçe verideki bir ölçüye dayanmalı ve iki dönemin değerlerini anmalı.
          "alan" şunlardan biridir: ilac_uyumu, agri, ruh_hali, aktivite, durum_bildirimi, veri_eksikligi.
        - anomali_var false ise duzey "yok" olur ve gerekceler boş kalır. anomali_var true ise en az bir gerekçe yaz.
        - oneri yakına yönelik tek cümlelik somut bir adımdır (ör. "Bugün arayıp ağrısının nasıl olduğunu sorun.").
          Teşhis koyma; ilaç başlatma, bırakma ya da doz değiştirme önerme.
        - Türkçe yaz; en fazla 5 gerekçe, her biri 300 karakterden kısa.
        """;

    private static readonly JsonSerializerOptions OzetJsonAyari = new() { WriteIndented = false };

    public static string OzetJson(AktiviteOzeti ozet) => JsonSerializer.Serialize(ozet, OzetJsonAyari);

    /// <summary>
    /// Modele gidecek istem. Yalnızca sayısal özet ve kural sinyalleri gider: yaşlının adı, kimliği, adresi,
    /// telefonu, hastalıkları ve serbest metin notları istemde yer almaz (veri en aza indirme).
    /// </summary>
    public static YapayZekaIstegi IstemOlustur(AktiviteOzeti ozet, KuralSonucu kural)
    {
        var sinyaller = kural.Sinyaller.Select(s => new { alan = s.Alan, duzey = DuzeyAdi(s.Duzey), aciklama = s.Aciklama });
        var kullanici = $"""
            Kayıt özeti:
            {OzetJson(ozet)}

            Kural sinyalleri (kural düzeyi: {DuzeyAdi(kural.Duzey)}):
            {JsonSerializer.Serialize(sinyaller, OzetJsonAyari)}
            """;
        return new YapayZekaIstegi(SistemIstemi, kullanici);
    }

    /// <summary>Yapılandırılmış çıktı için JSON şeması (API tarafında da uygulanır; burada yine de doğrulanır).</summary>
    public static readonly string CiktiSemasi = JsonSerializer.Serialize(new
    {
        type = "object",
        additionalProperties = false,
        required = new[] { "anomali_var", "duzey", "gerekceler", "oneri" },
        properties = new Dictionary<string, object>
        {
            ["anomali_var"] = new { type = "boolean" },
            ["duzey"] = new { type = "string", @enum = DuzeyAdlari.Keys.ToArray() },
            ["gerekceler"] = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    additionalProperties = false,
                    required = new[] { "alan", "aciklama" },
                    properties = new Dictionary<string, object>
                    {
                        ["alan"] = new { type = "string", @enum = Alanlar.ToArray() },
                        ["aciklama"] = new { type = "string" },
                    },
                },
            },
            ["oneri"] = new { type = "string" },
        },
    });

    public static string DuzeyAdi(RiskDuzeyi duzey) => DuzeyAdlari.First(d => d.Value == duzey).Key;

    // ---------------------------------------------------------------- 4) Doğrulama

    // İlaç başlatma/bırakma/doz değiştirme önerisi: istemde yasak; yine de yazılırsa yanıt reddedilir.
    private static readonly Regex IlacOnerisi = new(
        @"\b(doz\w*|ilac\w*|ilaç\w*)\b[^.]{0,40}\b(artır\w*|azalt\w*|kes(?!in)\w*|bırak\w*|değiştir\w*|başla\w*|yükselt\w*|düşür\w*)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Modelin ham yanıtını denetler. Geçersizse nedeni döner ve çağıran kural sonucuna düşer (yedek).
    /// Denetimler: biçim (JSON, alanlar, türler, sözlük) → iç tutarlılık → dayanak (gerekçe verideki bir ölçüye mi dayanıyor) → güvenlik.
    /// </summary>
    public static DogrulamaSonucu YanitiDogrula(string? ham, AktiviteOzeti ozet)
    {
        if (string.IsNullOrWhiteSpace(ham))
            return DogrulamaSonucu.Gecersiz("Boş yanıt.");

        var metin = ham.Trim();
        // Yapılandırılmış çıktıda olmaz; model yine de kod bloğu içinde dönerse ayıklanır.
        if (metin.StartsWith("```"))
        {
            var ilkSatir = metin.IndexOf('\n');
            var son = metin.LastIndexOf("```", StringComparison.Ordinal);
            if (ilkSatir > 0 && son > ilkSatir)
                metin = metin[(ilkSatir + 1)..son].Trim();
        }

        JsonDocument belge;
        try { belge = JsonDocument.Parse(metin); }
        catch (JsonException) { return DogrulamaSonucu.Gecersiz("Yanıt JSON değil."); }

        using (belge)
        {
            var kok = belge.RootElement;
            if (kok.ValueKind != JsonValueKind.Object)
                return DogrulamaSonucu.Gecersiz("Yanıt bir JSON nesnesi değil.");

            if (!kok.TryGetProperty("anomali_var", out var anomaliEl) || anomaliEl.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                return DogrulamaSonucu.Gecersiz("'anomali_var' eksik ya da true/false değil.");
            var anomaliVar = anomaliEl.GetBoolean();

            if (!kok.TryGetProperty("duzey", out var duzeyEl) || duzeyEl.ValueKind != JsonValueKind.String
                || !DuzeyAdlari.TryGetValue(duzeyEl.GetString()!, out var duzey))
                return DogrulamaSonucu.Gecersiz("'duzey' eksik ya da yok/dusuk/orta/yuksek dışında.");

            if (!kok.TryGetProperty("gerekceler", out var gerekcelerEl) || gerekcelerEl.ValueKind != JsonValueKind.Array)
                return DogrulamaSonucu.Gecersiz("'gerekceler' eksik ya da dizi değil.");
            if (gerekcelerEl.GetArrayLength() > EnFazlaGerekce)
                return DogrulamaSonucu.Gecersiz($"En fazla {EnFazlaGerekce} gerekçe olabilir.");

            var gerekceler = new List<YapayZekaGerekcesi>();
            foreach (var g in gerekcelerEl.EnumerateArray())
            {
                if (g.ValueKind != JsonValueKind.Object
                    || !g.TryGetProperty("alan", out var alanEl) || alanEl.ValueKind != JsonValueKind.String
                    || !g.TryGetProperty("aciklama", out var acEl) || acEl.ValueKind != JsonValueKind.String)
                    return DogrulamaSonucu.Gecersiz("Gerekçe 'alan' ve 'aciklama' metinlerini içermeli.");
                var alan = alanEl.GetString()!;
                var aciklama = acEl.GetString()!.Trim();
                if (!Alanlar.Contains(alan))
                    return DogrulamaSonucu.Gecersiz($"Bilinmeyen gerekçe alanı: '{alan}'.");
                if (aciklama.Length == 0 || aciklama.Length > EnUzunMetin)
                    return DogrulamaSonucu.Gecersiz($"Gerekçe açıklaması boş ya da {EnUzunMetin} karakterden uzun.");
                if (!DayanagiVarMi(alan, ozet))
                    return DogrulamaSonucu.Gecersiz($"Dayanaksız gerekçe: '{alan}' için veride kayıt yok.");
                if (IlacOnerisi.IsMatch(aciklama))
                    return DogrulamaSonucu.Gecersiz("Gerekçede ilaç/doz değişikliği önerisi var.");
                gerekceler.Add(new YapayZekaGerekcesi(alan, aciklama));
            }

            string? oneri = null;
            if (kok.TryGetProperty("oneri", out var oneriEl) && oneriEl.ValueKind != JsonValueKind.Null)
            {
                if (oneriEl.ValueKind != JsonValueKind.String)
                    return DogrulamaSonucu.Gecersiz("'oneri' metin değil.");
                oneri = oneriEl.GetString()!.Trim();
                if (oneri.Length > EnUzunMetin)
                    return DogrulamaSonucu.Gecersiz($"Öneri {EnUzunMetin} karakterden uzun.");
                if (IlacOnerisi.IsMatch(oneri))
                    return DogrulamaSonucu.Gecersiz("Öneride ilaç/doz değişikliği var.");
                if (oneri.Length == 0)
                    oneri = null;
            }

            // İç tutarlılık
            if (!anomaliVar && duzey != RiskDuzeyi.Yok)
                return DogrulamaSonucu.Gecersiz("Tutarsız: anomali yok denmiş ama düzey 'yok' değil.");
            if (anomaliVar && duzey == RiskDuzeyi.Yok)
                return DogrulamaSonucu.Gecersiz("Tutarsız: anomali var denmiş ama düzey 'yok'.");
            if (anomaliVar && gerekceler.Count == 0)
                return DogrulamaSonucu.Gecersiz("Anomali var denmiş ama gerekçe yok.");

            return DogrulamaSonucu.Tamam(new YapayZekaKarari(anomaliVar, duzey, gerekceler, oneri));
        }
    }

    // Model, verisi olmayan bir ölçüye dayanarak gerekçe yazamaz (uydurma/halüsinasyon denetimi).
    private static bool DayanagiVarMi(string alan, AktiviteOzeti o) => alan switch
    {
        "ilac_uyumu" => o.Son.PlanlananDoz + o.Onceki.PlanlananDoz > 0,
        "agri" => o.Son.OrtAgri is not null || o.Onceki.OrtAgri is not null,
        "ruh_hali" => o.Son.OrtRuhHali is not null || o.Onceki.OrtRuhHali is not null,
        "aktivite" => o.Son.AktiviteSayisi + o.Onceki.AktiviteSayisi > 0,
        _ => true,   // durum_bildirimi ve veri_eksikligi sayılarla her zaman ifade edilebilir
    };

    // ---------------------------------------------------------------- Birleştirme

    /// <summary>
    /// Son karar. Model kuraldan en çok bir düzey yukarı ya da aşağı gidebilir; kural "Yüksek" ise düşüremez.
    /// Böylece model ne bir kritik sinyali gizleyebilir ne de kural hiçbir şey görmezken tek başına olay açtırabilir
    /// (kural "Yok" iken en fazla "Düşük" → olay açılmaz, yalnızca panelde görünür).
    /// </summary>
    public static RiskDuzeyi SonDuzey(RiskDuzeyi kural, RiskDuzeyi? yapayZeka)
    {
        if (yapayZeka is not { } yz || kural == RiskDuzeyi.Yuksek)
            return kural;
        var alt = (RiskDuzeyi)Math.Max((int)RiskDuzeyi.Yok, (int)kural - 1);
        var ust = (RiskDuzeyi)Math.Min((int)RiskDuzeyi.Yuksek, (int)kural + 1);
        return (RiskDuzeyi)Math.Clamp((int)yz, (int)alt, (int)ust);
    }

    public static bool OlayGerekirMi(RiskDuzeyi sonuc) => sonuc >= RiskDuzeyi.Orta;

    public static OlaySeviyesi OlaySeviyesi(RiskDuzeyi sonuc) => sonuc >= RiskDuzeyi.Yuksek ? Entities.Enums.OlaySeviyesi.Yuksek : Entities.Enums.OlaySeviyesi.Orta;

    public static string Kisalt(string metin, int uzunluk) => metin.Length <= uzunluk ? metin : metin[..uzunluk] + "…";
}
