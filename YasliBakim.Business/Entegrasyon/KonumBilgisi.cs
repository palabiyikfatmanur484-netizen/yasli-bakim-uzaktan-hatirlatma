namespace YasliBakim.Business.Entegrasyon;

/// <summary>Tarayıcının (Geolocation API) bildirdiği konum. Dogruluk: metre cinsinden yarıçap.</summary>
public record KonumBilgisi(double Enlem, double Boylam, double? Dogruluk = null);
