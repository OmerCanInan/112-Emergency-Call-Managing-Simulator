// VY servisi (şimdilik: arayan uygulaması + ses servisine iletim).
//
// Uçlar:
//   GET  /         → arayan sayfası (wwwroot/arayan.html)
//   GET  /saglik   → {"durum": "hazir", "ses": <ses servisinin durumu>, "en_uzun_sn"}
//   POST /konum    → {lat, lon, dogruluk} → konum değerlendirmesi (sayfa, kayda başlamadan sorar)
//   POST /cagri    → çok parçalı form: ses (dosya), lat, lon, dogruluk → çağrı numarası + metin
//
// Gizlilik: ses diske yazılmaz (bellekten Python'a iletilir); istek kayıtları kapalı;
// hata mesajlarında metin yok.
// Sonraki adım (akış 1. madde): /cagri'nin sonucu ana kayıt tablosuna (hash) yazılacak.

using System.Globalization;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Vy.Motor;

namespace Vy.Servis;

public static class Uygulama
{
    public record KonumIstegi(double? Lat, double? Lon, double? Dogruluk);

    static IResult Hata(string kod, string mesaj, int http) =>
        Results.Json(new { Durum = "hata", Hata = new { Kod = kod, Mesaj = mesaj } }, VyAyar.Json, statusCode: http);

    // Tarayıcı sayıları "39.9" diye (noktayla) gönderir; Türkçe Windows'ta virgül beklenmesin diye
    // InvariantCulture ile okunur.
    static double? Sayi(string? s) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;

    // NE İŞE YARAR: Servisi kurar. cevirici: gerçekte HttpSesCevirici, testlerde sahte.
    //   dinle: hangi adres ve kapıdan dinleneceği (Program.cs ve testler belirler).
    public static WebApplication Olustur(VyAyar ayar, ISesCevirici cevirici, Action<KestrelServerOptions> dinle)
    {
        string kok = VyAyar.KokBul();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = Path.Combine(kok, "Vy"),
            WebRootPath = "wwwroot",
        });
        builder.WebHost.ConfigureKestrel(dinle);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);       // istek kayıtları tutulmaz
        builder.Services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.PropertyNamingPolicy = VyAyar.Json.PropertyNamingPolicy;
            o.SerializerOptions.Encoder = VyAyar.Json.Encoder;
        });
        var app = builder.Build();
        long sayac = 0;                                            // çağrı numarası

        app.MapGet("/", () => Results.File(Path.Combine(app.Environment.WebRootPath, "arayan.html"),
                                           "text/html; charset=utf-8"));

        app.MapGet("/saglik", async (CancellationToken iptal) =>
            Results.Json(new { Durum = "hazir", Ses = await cevirici.SaglikAsync(iptal), EnUzunSn = ayar.Ses.EnUzunSn },
                         VyAyar.Json));

        app.MapPost("/konum", (KonumIstegi k) =>
            Results.Json(Konum.Degerlendir(k.Lat, k.Lon, k.Dogruluk, ayar.Konum), VyAyar.Json));

        // NE İŞE YARAR: Çağrıyı alır: konum kontrolü → ses → (Python) metin → çağrı numarası.
        app.MapPost("/cagri", async (HttpRequest istek, CancellationToken iptal) =>
        {
            if (!istek.HasFormContentType)
                return Hata("gecersiz_istek", "Form verisi bekleniyordu", 400);
            var form = await istek.ReadFormAsync(iptal);
            var k = Konum.Degerlendir(Sayi(form["lat"]), Sayi(form["lon"]), Sayi(form["dogruluk"]), ayar.Konum);
            if (k.Durum == "disarida")
                return Results.Json(new { Durum = "elendi", Konum = k, k.Mesaj }, VyAyar.Json, statusCode: 403);

            var dosya = form.Files["ses"];
            if (dosya is null || dosya.Length == 0)
                return Hata("bos_ses", "Ses kaydı boş", 400);
            if (dosya.Length > ayar.Ses.EnBuyukBayt)
                return Hata("cok_buyuk", "Ses kaydı çok uzun", 400);

            using var bellek = new MemoryStream();
            await dosya.CopyToAsync(bellek, iptal);

            SesSonucu s;
            try
            {
                s = await cevirici.CevirAsync(bellek.ToArray(), dosya.FileName, dosya.ContentType, iptal);
            }
            catch (SesServisiHatasi e)
            {
                return Hata(e.Kod, e.Message, e.Http);
            }
            catch (Exception)
            {
                return Hata("cevrilemedi", "Ses metne çevrilemedi; çağrı karşılayıcı elle yazacak", 500);
            }

            string cagriId = $"C{Interlocked.Increment(ref sayac):D6}";
            return Results.Json(new
            {
                Durum = "alindi", CagriId = cagriId, s.Metin, s.Guven, s.SesSn, s.IslemeMs, s.Cihaz, Konum = k,
            }, VyAyar.Json);
        });

        return app;
    }
}
