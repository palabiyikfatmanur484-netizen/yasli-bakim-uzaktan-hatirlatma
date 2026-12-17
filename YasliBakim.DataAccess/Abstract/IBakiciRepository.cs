using YasliBakim.Entities.Concrete;

namespace YasliBakim.DataAccess.Abstract;

public interface IBakiciRepository : IGenericRepository<Bakici>
{
    Task<Bakici?> GetByEpostaAsync(string eposta);
    Task<List<Yasli>> GetYaslilariAsync(int bakiciId);

    // Bakıcı silinmeden önce: aldığı bildirimler izlenir hâle getirilir; EF silme sırasında alıcı alanını NULL yapar
    // (veritabanında NO ACTION olduğu için bu adım olmadan silme FK hatası verirdi).
    Task AldigiBildirimleriYukleAsync(int bakiciId);
}
