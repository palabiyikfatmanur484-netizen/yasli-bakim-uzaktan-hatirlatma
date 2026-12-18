# Yaşlı Bakım – konteyner imajı (Hafta 14).
# Not: Bu dosya geliştirme makinesinde Docker olmadığı için derlenip denenmedi; aynı yayın çıktısı
# (dotnet publish) Production ortamında ortam değişkenleriyle çalıştırılarak doğrulandı. Ayrıntı: docs/Kurulum.md

# 1) Derleme: SDK imajında yayınla. Önce yalnızca proje dosyaları kopyalanır: kod değişince paket geri yükleme katmanı önbellekten gelir.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS derleme
WORKDIR /src
COPY Directory.Build.props ./
COPY YasliBakim.Entities/YasliBakim.Entities.csproj YasliBakim.Entities/
COPY YasliBakim.DataAccess/YasliBakim.DataAccess.csproj YasliBakim.DataAccess/
COPY YasliBakim.Business/YasliBakim.Business.csproj YasliBakim.Business/
COPY yaslibakimapp/yaslibakimapp.csproj yaslibakimapp/
RUN dotnet restore yaslibakimapp/yaslibakimapp.csproj
COPY YasliBakim.Entities/ YasliBakim.Entities/
COPY YasliBakim.DataAccess/ YasliBakim.DataAccess/
COPY YasliBakim.Business/ YasliBakim.Business/
COPY yaslibakimapp/ yaslibakimapp/
RUN dotnet publish yaslibakimapp/yaslibakimapp.csproj -c Release -o /app --no-restore

# 2) Çalışma: yalnızca ASP.NET çalışma zamanı (SDK yok, daha küçük ve daha az saldırı yüzeyi).
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=derleme /app .

# Konteyner varsayılanı UTC'dir; hatırlatma saatleri yerel saate göre çalışır (08:00 ilacı 11:00'de gelmesin).
ENV TZ=Europe/Istanbul \
    ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    VeriKoruma__AnahtarKlasoru=/home/app/anahtarlar

# Oturum çerezi anahtarları için kalıcı klasör (birim bağlanır); uygulama root olmayan kullanıcıyla çalışır.
RUN mkdir -p /home/app/anahtarlar && chown "$APP_UID" /home/app/anahtarlar
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "yaslibakimapp.dll"]
