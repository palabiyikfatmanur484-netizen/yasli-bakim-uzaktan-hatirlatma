namespace YasliBakim.Business.Abstract;

/// <summary>
/// Kayıtlara bakarak kendiliğinden anomali olayı üreten kontroller (Hafta 10).
/// Kötü ruh hali / ağrı anomalisi bildirim anında AktiviteManager'da, kaçırılan doz HatirlatmaTakipManager'da üretilir;
/// burada ise "bir şey olmaması" ile anlaşılan durumlar var: yaşlıdan uzun süre haber alınamaması.
/// </summary>
public interface IAnomaliService
{
    // Aktif hesabı olan her yaşlı için son yaşam belirtisine (kayıt veya giriş) bakar; gündüz saatinde 12 saati geçen sessizlikte olay açar.
    // Aynı sessizlik dönemi için ikinci olay açılmaz. Döndürdüğü değer açılan olay sayısıdır.
    Task<int> SessizlikleriIsleAsync();
}
