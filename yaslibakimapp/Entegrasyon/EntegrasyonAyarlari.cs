namespace yaslibakimapp.Entegrasyon;

/// <summary>
/// appsettings.json "Bildirim:Ntfy" bölümü. Erişim anahtarı (Token) dosyaya YAZILMAZ: ortam değişkeni
/// (Bildirim__Ntfy__Token) ya da geliştirmede "dotnet user-secrets" ile verilir. Bkz. docs/Entegrasyon.md.
/// </summary>
public class NtfyAyarlari
{
    public const string Bolum = "Bildirim:Ntfy";

    public string SunucuAdresi { get; set; } = "https://ntfy.sh";
    // Korumalı (erişim kontrollü) konular ya da kendi ntfy sunucunuz için. Boşsa anonim gönderilir.
    public string? Token { get; set; }
    public int ZamanAsimiSaniye { get; set; } = 10;
}

/// <summary>appsettings.json "Konum:Nominatim" bölümü (OpenStreetMap ters kodlama; anahtar gerektirmez).</summary>
public class NominatimAyarlari
{
    public const string Bolum = "Konum:Nominatim";

    public bool Etkin { get; set; } = true;
    public string SunucuAdresi { get; set; } = "https://nominatim.openstreetmap.org";
    // Nominatim kullanım politikası: uygulamayı tanıtan bir User-Agent zorunlu, en fazla saniyede 1 istek.
    public string KullaniciAjani { get; set; } = "YasliBakim/egitim-projesi";
    public int ZamanAsimiSaniye { get; set; } = 5;
}
