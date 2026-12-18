using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace yaslibakimapp;

/// <summary>
/// Uygulama yalnızca Türkçedir: tarih, gün adı ve ondalık ayırıcı sunucunun dilinden bağımsız olarak tr-TR biçimindedir.
/// Hafta 14: geliştirme makinesi tr-TR olduğu için fark edilmemişti; Linux konteynerinde (kültür "invariant") ya da
/// İngilizce bir sunucuda "Pzt" yerine "Mon", "%98,1" yerine "98.1" görünecek ve formdaki ondalık sayılar farklı okunacaktı.
/// </summary>
public static class Kultur
{
    public static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Arka plan servisleri (istek dışı iş parçacıkları) için de varsayılan kültür.</summary>
    public static void VarsayilaniAyarla()
    {
        CultureInfo.DefaultThreadCurrentCulture = Turkce;
        CultureInfo.DefaultThreadCurrentUICulture = Turkce;
    }

    /// <summary>Her istekte tr-TR; tarayıcının Accept-Language başlığı yok sayılır (desteklenen tek dil).</summary>
    public static RequestLocalizationOptions IstekSecenekleri() => new()
    {
        DefaultRequestCulture = new RequestCulture(Turkce),
        SupportedCultures = [Turkce],
        SupportedUICultures = [Turkce],
    };
}
