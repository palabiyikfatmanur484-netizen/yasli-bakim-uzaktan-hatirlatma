namespace YasliBakim.Business.Entegrasyon;

/// <summary>
/// Koordinatı okunabilir adrese çevirir (ters kodlama, Hafta 9). Servis kapalıysa, yanıt vermezse ya da sonuç yoksa
/// null döner, istisna fırlatmaz: adres "olsa iyi olur" bilgisidir, acil bildirimi engellememelidir.
/// </summary>
public interface IKonumServisi
{
    Task<string?> AdresBulAsync(double enlem, double boylam, CancellationToken iptal = default);
}
