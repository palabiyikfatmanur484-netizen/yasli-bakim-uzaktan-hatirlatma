using System.Reflection;

namespace yaslibakimapp;

/// <summary>
/// Çalışan sürüm (Directory.Build.props içindeki &lt;Version&gt;). Sayfa altında gösterilir; demo ve hata
/// bildiriminde "hangi sürümdeydin?" sorusunun cevabıdır.
/// </summary>
public static class UygulamaSurumu
{
    // .NET derlemede sürümün sonuna commit kimliğini ekler ("0.1.0+6404e54..."); ekranda yalnızca sürüm gösterilir.
    public static readonly string Metin =
        (typeof(UygulamaSurumu).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?")
        .Split('+')[0];
}
