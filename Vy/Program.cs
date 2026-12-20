// VY servisini başlatır.
//
//   dotnet run --project Vy            ← yalnızca bu bilgisayar: http://127.0.0.1:8200
//   dotnet run --project Vy -- --ag    ← telefonlar da bağlanır: https://<bilgisayarın IP'si>:8200
//                                        (calisma/sertifika/ içinde mkcert sertifikası gerekir)
//
// Önce Python ses servisi açılmalı (ses/ klasöründe):  uv run python -m ses_servisi

using System.Net;
using System.Security.Cryptography.X509Certificates;
using Vy;
using Vy.Servis;

var ayar = VyAyar.Yukle();
var s = ayar.Servis;
var cevirici = new HttpSesCevirici(s.SesServisi, TimeSpan.FromSeconds(s.SesZamanSiniriSn));

WebApplication app;
if (args.Contains("--ag"))
{
    string kok = VyAyar.KokBul();
    string sert = Path.Combine(kok, s.Sertifika), anahtar = Path.Combine(kok, s.Anahtar);
    if (!File.Exists(sert) || !File.Exists(anahtar))
    {
        Console.Error.WriteLine($"Sertifika yok: {sert} ve {anahtar} gerekli (README'deki mkcert adımlarına bak).");
        return 1;
    }
    // Windows, PEM'den okunan geçici anahtarı HTTPS'te kullanamıyor; PKCS#12'ye çevirip yeniden yüklüyoruz.
    using var pem = X509Certificate2.CreateFromPemFile(sert, anahtar);
    var sertifika = X509CertificateLoader.LoadPkcs12(pem.Export(X509ContentType.Pkcs12), null);
    app = Uygulama.Olustur(ayar, cevirici, k => k.Listen(IPAddress.Parse(s.AgAdresi), s.Kapi, l => l.UseHttps(sertifika)));
    Console.WriteLine($"VY servisi: https://<bu bilgisayarın IP'si>:{s.Kapi}  (ses servisi: {s.SesServisi})");
}
else
{
    app = Uygulama.Olustur(ayar, cevirici, k => k.Listen(IPAddress.Parse(s.Adres), s.Kapi));
    Console.WriteLine($"VY servisi: http://{s.Adres}:{s.Kapi}  (ses servisi: {s.SesServisi})");
}
await app.RunAsync();
return 0;
