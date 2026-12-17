using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Html;

namespace yaslibakimapp.Grafikler;

/// <summary>Günlük bir değer. Deger null = o gün veri yok: çizgide boşluk bırakılır, sıfır olarak çizilmez.</summary>
public record GrafikNoktasi(DateOnly Gun, double? Deger, string Ipucu);

public record CubukSatiri(string Ad, int Sayi);

/// <summary>
/// Hafta 12 – sunucu tarafında üretilen SVG grafikler (JavaScript ve dış kütüphane yok; yazdırınca da görünür).
/// Kurallar: tek seri = tek renk, lejant yok (başlık ne çizildiğini söyler); tek y ekseni; ince işaretler (2px çizgi,
/// en çok 24px sütun, 4px yuvarlatılmış uç); silik ızgara; eksik gün boşluk; her gün için üzerine gelince ipucu (title).
/// Her grafiğin altında aynı verinin tablosu bulunur (ekran okuyucu ve renk görme farklılığı için).
/// </summary>
public static class SvgGrafik
{
    // viewBox birimleri. Grafik kartın genişliğine ölçeklenir; 560 birim yarım sayfa kartta yaklaşık 1:1 görünür.
    private const double G = 560, Y = 200, Sag = 14, Ust = 14, Alt = 26;
    private const double CizimY = Y - Ust - Alt;
    private const double HarfGenisligi = 7;          // 12px yazı için ortalama karakter genişliği (yaklaşık)
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    // Türkçe harfler olduğu gibi kalır; yalnızca <, >, &, " gibi HTML'de anlamı olan karakterler kodlanır.
    private static readonly HtmlEncoder Kodla = HtmlEncoder.Create(UnicodeRanges.All);

    private static string S(double d) => d.ToString("0.#", Inv);

    /// <summary>Sol boşluk en uzun eksen etiketine göre: "Çok kötü" gibi metin etiketler kesilmesin.</summary>
    private readonly record struct Cerceve(double Sol, int Adet)
    {
        public double CizimG => G - Sol - Sag;
        public double Bant => CizimG / Math.Max(1, Adet);
        public double X(int i) => Sol + Bant * (i + 0.5);
    }

    private static Cerceve CerceveOlustur(IReadOnlyList<double> tikler, Func<double, string> tikMetni, int adet) =>
        new(Math.Max(36, tikler.Select(t => tikMetni(t).Length).DefaultIfEmpty(0).Max() * HarfGenisligi + 12), adet);

    public static IHtmlContent Cizgi(string erisimAdi, IReadOnlyList<GrafikNoktasi> noktalar, double min, double max,
        IReadOnlyList<double> tikler, Func<double, string> tikMetni, double? referans = null, string? referansAdi = null)
    {
        var c = CerceveOlustur(tikler, tikMetni, noktalar.Count);
        var sb = Baslat(erisimAdi, Y);
        Eksenler(sb, c, noktalar, min, max, tikler, tikMetni);
        double Yd(double v) => Ust + CizimY * (1 - (Math.Clamp(v, min, max) - min) / (max - min));

        // Ardışık dolu günler bir parça; boş gün parçayı böler.
        var parcalar = new List<List<int>>();
        List<int>? parca = null;
        for (var i = 0; i < noktalar.Count; i++)
        {
            if (noktalar[i].Deger is null) { parca = null; continue; }
            if (parca is null) parcalar.Add(parca = []);
            parca.Add(i);
        }
        Referans(sb, c, referans, referansAdi, Yd);
        foreach (var p in parcalar.Where(p => p.Count > 1))
            sb.Append("<path class=\"seri-cizgi\" d=\"")
              .Append(string.Join(' ', p.Select((i, k) => $"{(k == 0 ? 'M' : 'L')}{S(c.X(i))},{S(Yd(noktalar[i].Deger!.Value))}")))
              .Append("\"/>");
        // Tek günlük parçalar (iki yanı boş) çizgiyle görünmez: nokta olarak; ayrıca son değerin ucunda nokta.
        var sonDolu = parcalar.LastOrDefault()?.Last();
        foreach (var i in parcalar.Where(p => p.Count == 1).Select(p => p[0]).Append(sonDolu ?? -1).Where(i => i >= 0).Distinct())
            sb.Append($"<circle class=\"seri-nokta\" cx=\"{S(c.X(i))}\" cy=\"{S(Yd(noktalar[i].Deger!.Value))}\" r=\"4\"/>");
        Isabetler(sb, c, noktalar);
        return Bitir(sb);
    }

    public static IHtmlContent Sutun(string erisimAdi, IReadOnlyList<GrafikNoktasi> noktalar, double max,
        IReadOnlyList<double> tikler, Func<double, string> tikMetni, double? referans = null, string? referansAdi = null)
    {
        var c = CerceveOlustur(tikler, tikMetni, noktalar.Count);
        var sb = Baslat(erisimAdi, Y);
        Eksenler(sb, c, noktalar, 0, max, tikler, tikMetni);
        var genislik = Math.Clamp(c.Bant - 2, 1, 24);   // komşu sütunlar arasında en az 2px boşluk
        var taban = Ust + CizimY;
        for (var i = 0; i < noktalar.Count; i++)
        {
            var x0 = c.X(i) - genislik / 2;
            if (noktalar[i].Deger is not { } v)
            {
                // Veri yok: tabanda kısa gri çizgi ("0" değil, "bilinmiyor").
                sb.Append($"<line class=\"eksik\" x1=\"{S(x0)}\" x2=\"{S(x0 + genislik)}\" y1=\"{S(taban - 1)}\" y2=\"{S(taban - 1)}\"/>");
                continue;
            }
            if (v <= 0) continue;
            var y = Ust + CizimY * (1 - Math.Min(v, max) / max);
            var r = Math.Min(4, Math.Min(genislik / 2, taban - y));
            // Üst köşeler yuvarlak, taban köşeleri kare.
            sb.Append($"<path class=\"seri-sutun\" d=\"M{S(x0)},{S(taban)}V{S(y + r)}Q{S(x0)},{S(y)} {S(x0 + r)},{S(y)}" +
                      $"H{S(x0 + genislik - r)}Q{S(x0 + genislik)},{S(y)} {S(x0 + genislik)},{S(y + r)}V{S(taban)}Z\"/>");
        }
        Referans(sb, c, referans, referansAdi, v => Ust + CizimY * (1 - Math.Min(v, max) / max));
        Isabetler(sb, c, noktalar);
        return Bitir(sb);
    }

    /// <summary>Sıralı yatay çubuklar (ör. olay türleri). Değer çubuğun ucunda yazılı.</summary>
    public static IHtmlContent YatayCubuk(string erisimAdi, IReadOnlyList<CubukSatiri> satirlar)
    {
        const double SatirY = 30, Kalinlik = 16, DegerAlani = 40;
        var etiket = Math.Clamp(satirlar.Select(s => s.Ad.Length).DefaultIfEmpty(0).Max() * HarfGenisligi + 16, 80, 260);
        var yukseklik = Math.Max(1, satirlar.Count) * SatirY + 4;
        var sb = Baslat(erisimAdi, yukseklik);
        var enBuyuk = Math.Max(1, satirlar.Count == 0 ? 1 : satirlar.Max(s => s.Sayi));
        var olcek = (G - etiket - DegerAlani) / enBuyuk;
        sb.Append($"<line class=\"taban\" x1=\"{S(etiket)}\" x2=\"{S(etiket)}\" y1=\"0\" y2=\"{S(yukseklik)}\"/>");
        for (var i = 0; i < satirlar.Count; i++)
        {
            var (ad, sayi) = (satirlar[i].Ad, satirlar[i].Sayi);
            var yOrta = i * SatirY + SatirY / 2 + 2;
            var w = sayi * olcek;
            var r = Math.Min(4, w / 2);
            sb.Append($"<g><title>{Kodla.Encode($"{ad}: {sayi}")}</title>");
            sb.Append($"<text class=\"eksen-metni\" x=\"{S(etiket - 8)}\" y=\"{S(yOrta)}\" text-anchor=\"end\" dominant-baseline=\"middle\">{Kodla.Encode(ad)}</text>");
            if (w > 0)
            {
                var y0 = yOrta - Kalinlik / 2;
                sb.Append($"<path class=\"seri-sutun\" d=\"M{S(etiket)},{S(y0)}H{S(etiket + w - r)}Q{S(etiket + w)},{S(y0)} {S(etiket + w)},{S(y0 + r)}" +
                          $"V{S(y0 + Kalinlik - r)}Q{S(etiket + w)},{S(y0 + Kalinlik)} {S(etiket + w - r)},{S(y0 + Kalinlik)}H{S(etiket)}Z\"/>");
            }
            sb.Append($"<text class=\"deger-metni\" x=\"{S(etiket + w + 6)}\" y=\"{S(yOrta)}\" dominant-baseline=\"middle\">{sayi}</text>");
            sb.Append($"<rect class=\"isabet\" x=\"0\" y=\"{S(i * SatirY + 2)}\" width=\"{S(G)}\" height=\"{S(SatirY)}\"/></g>");
        }
        return Bitir(sb);
    }

    private static StringBuilder Baslat(string erisimAdi, double yukseklik) =>
        new StringBuilder().Append($"<svg class=\"grafik\" viewBox=\"0 0 {S(G)} {S(yukseklik)}\" role=\"img\" aria-label=\"{Kodla.Encode(erisimAdi)}\">");

    private static HtmlString Bitir(StringBuilder sb) => new(sb.Append("</svg>").ToString());

    private static void Eksenler(StringBuilder sb, Cerceve c, IReadOnlyList<GrafikNoktasi> noktalar, double min, double max,
        IReadOnlyList<double> tikler, Func<double, string> tikMetni)
    {
        foreach (var t in tikler)
        {
            var y = Ust + CizimY * (1 - (t - min) / (max - min));
            sb.Append($"<line class=\"{(t == min ? "taban" : "izgara")}\" x1=\"{S(c.Sol)}\" x2=\"{S(G - Sag)}\" y1=\"{S(y)}\" y2=\"{S(y)}\"/>");
            sb.Append($"<text class=\"eksen-metni\" x=\"{S(c.Sol - 6)}\" y=\"{S(y)}\" text-anchor=\"end\" dominant-baseline=\"middle\">{Kodla.Encode(tikMetni(t))}</text>");
        }
        if (noktalar.Count == 0) return;
        // X ekseni: ilk, orta ve son gün (her gün yazılırsa 90 günde okunmaz; ayrıntı ipucunda ve tabloda).
        foreach (var i in new[] { 0, noktalar.Count / 2, noktalar.Count - 1 }.Distinct())
        {
            var hiza = i == 0 ? "start" : i == noktalar.Count - 1 ? "end" : "middle";
            var x = i == 0 ? c.Sol : i == noktalar.Count - 1 ? G - Sag : c.X(i);
            sb.Append($"<text class=\"eksen-metni\" x=\"{S(x)}\" y=\"{S(Y - 6)}\" text-anchor=\"{hiza}\">{noktalar[i].Gun.ToString("dd.MM", Inv)}</text>");
        }
    }

    private static void Referans(StringBuilder sb, Cerceve c, double? deger, string? ad, Func<double, double> yHesapla)
    {
        if (deger is not { } d) return;
        var y = yHesapla(d);
        sb.Append($"<line class=\"referans\" x1=\"{S(c.Sol)}\" x2=\"{S(G - Sag)}\" y1=\"{S(y)}\" y2=\"{S(y)}\"/>");
        if (ad is not null)
            // Çizgi grafiğin üst kısmındaysa ad çizginin altına, değilse üstüne yazılır (kenardan taşmasın).
            sb.Append($"<text class=\"referans-metni\" x=\"{S(G - Sag)}\" y=\"{S(y < Ust + 16 ? y + 14 : y - 5)}\" text-anchor=\"end\">{Kodla.Encode(ad)}</text>");
    }

    // Her gün için grafiğin tam yüksekliğinde görünmez bir alan: işaretin kendisinden büyük, üzerine gelince ipucu.
    private static void Isabetler(StringBuilder sb, Cerceve c, IReadOnlyList<GrafikNoktasi> noktalar)
    {
        for (var i = 0; i < noktalar.Count; i++)
            sb.Append($"<rect class=\"isabet\" x=\"{S(c.Sol + c.Bant * i)}\" y=\"{S(Ust)}\" width=\"{S(c.Bant)}\" height=\"{S(CizimY)}\">" +
                      $"<title>{Kodla.Encode(noktalar[i].Ipucu)}</title></rect>");
    }
}
