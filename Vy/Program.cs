// VY servisini başlatır.
//
//   dotnet run --project Vy            ← yalnızca bu bilgisayar: http://127.0.0.1:8200
//   dotnet run --project Vy -- --ag    ← telefonlar da bağlanır: https://<bilgisayarın IP'si>:8200
//                                        (calisma/sertifika/ içinde mkcert sertifikası gerekir)

using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Vy;
using Vy.Motor;
using Vy.Servis;
using Vy.VeriYapilari;

var ayar = VyAyar.Yukle();
var s = ayar.Servis;

Action<KestrelServerOptions> dinle;
string adres;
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
    dinle = k => k.Listen(IPAddress.Parse(s.AgAdresi), s.Kapi, l => l.UseHttps(sertifika));
    adres = $"https://<bu bilgisayarın IP'si>:{s.Kapi}";
}
else
{
    dinle = k => k.Listen(IPAddress.Parse(s.Adres), s.Kapi);
    adres = $"http://{s.Adres}:{s.Kapi}";
}

var app = Uygulama.Olustur(ayar, new KayitTablosu<Cagri>(), dinle);
Console.WriteLine($"VY servisi: {adres} · durdurmak için Ctrl+C");
await app.RunAsync();
return 0;
