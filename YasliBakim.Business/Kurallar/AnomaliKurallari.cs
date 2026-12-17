using YasliBakim.Entities.Concrete;
using YasliBakim.Entities.Enums;

namespace YasliBakim.Business.Kurallar;

/// <summary>
/// Anomali ve bildirim iş kuralları (Hafta 10). Eşikler tek yerde tutulur; değiştirmek için yalnızca burası düzenlenir.
/// </summary>
public static class AnomaliKurallari
{
    // --- Sessizlik ---

    // Yaşlıdan bu kadar süre hiçbir yaşam belirtisi gelmezse yakınlar uyarılır.
    public static readonly TimeSpan SessizlikSuresi = TimeSpan.FromHours(12);

    // Gece uyku saatlerinde sessizlik doğaldır; uyarı yalnızca gündüz verilir.
    // Akşam 20:00'den beri ses yoksa uyarı sabah 09:00'da gelir, gece 08:00'de yakınlar uyandırılmaz.
    public static readonly TimeOnly GunduzBaslangic = new(9, 0);
    public static readonly TimeOnly GunduzBitis = new(21, 0);

    public static bool GunduzMu(DateTime zaman)
    {
        var saat = TimeOnly.FromDateTime(zaman);
        return saat >= GunduzBaslangic && saat < GunduzBitis;
    }

    public static bool SessizlikUyarisiGerekirMi(DateTime sonYasamBelirtisi, DateTime simdi) =>
        simdi - sonYasamBelirtisi >= SessizlikSuresi && GunduzMu(simdi);

    /// <summary>
    /// Kayıt yaşlının iyi olduğuna dair bir işaret mi? Sistemin otomatik yazdığı "Kaçırıldı" kaydı değildir
    /// (yaşlı yanıt vermediği için oluşur). Yaptım/Atla, günlük durum ve aktivite (bakıcının girdiği dahil) işarettir.
    /// </summary>
    public static bool YasamBelirtisiMi(AktiviteKaydi kayit) =>
        !(kayit.Tur == AktiviteTuru.HatirlatmaOnayi && kayit.Durum == AktiviteDurumu.Kacirildi);

    // --- Seviye yükseltme ---

    // Art arda bu kadar ilaç dozu alınmazsa (atlandı veya kaçırıldı) olay Kritik'e yükselir.
    public const int ArdisikKacirmaEsigi = 3;

    // Art arda sayımda geriye bakılan en uzun süre (eski kayıtlar sayıma girmez, sorgu küçük kalır).
    public static readonly TimeSpan ArdisikBakisSuresi = TimeSpan.FromDays(3);

    public static bool DozAlinmadiMi(AktiviteDurumu? durum) => durum is AktiviteDurumu.Atlandi or AktiviteDurumu.Kacirildi;

    /// <summary>
    /// En yeniden en eskiye sıralı doz sonuçlarında, en baştan itibaren art arda kaç doz alınmamış.
    /// İlk alınan doz (Tamamlandı/Gecikti) sayımı keser.
    /// </summary>
    public static int ArdisikAlinmayanSayisi(IEnumerable<AktiviteDurumu?> enYenidenEskiye) =>
        enYenidenEskiye.TakeWhile(DozAlinmadiMi).Count();

    public static bool KritikeYukselirMi(int ardisikAlinmayan) => ardisikAlinmayan >= ArdisikKacirmaEsigi;

    // --- Toplu kapatma ---

    // Tek istekte en fazla bu kadar olay kapatılabilir (istek boyutu sınırlı kalsın).
    public const int TopluKapatmaSiniri = 200;
}
