using YasliBakim.Entities.Concrete;

namespace YasliBakim.DataAccess.Abstract;

public interface IAktiviteAnaliziRepository : IGenericRepository<AktiviteAnalizi>
{
    // Her yaşlının en son analiz zamanı. Hiç analizi olmayan yaşlı sözlükte yer almaz.
    Task<Dictionary<int, DateTime>> GetSonAnalizZamanlariAsync();

    // Verilen yaşlıların her biri için en son analiz (izlenmeyen nesne).
    Task<List<AktiviteAnalizi>> GetSonAnalizlerAsync(IReadOnlyCollection<int> yasliIdler);
}
