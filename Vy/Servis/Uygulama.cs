// VY servisi (şimdilik: arayan sayfası + ana kayıt tablosu).
//
// Uçlar:
//   GET  /         → arayan sayfası (wwwroot/arayan.html)
//   GET  /saglik   → {"durum": "hazir", "en_uzun_metin"}
//   POST /konum    → {lat, lon, dogruluk} → konum değerlendirmesi (sayfa açılınca sorar)
//   POST /cagri    → {metin, lat, lon, dogruluk} → çağrı numarası
//
// Gizlilik: çağrı kaydı yalnızca bellekte durur; istek kayıtları kapalı; hata mesajlarında metin yok.

using System.Text.Json;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Vy.Motor;
using Vy.VeriYapilari;

namespace Vy.Servis;

public static class Uygulama
{
    public record KonumIstegi(double? Lat, double? Lon, double? Dogruluk);
    public record CagriIstegi(string? Metin, double? Lat, double? Lon, double? Dogruluk);

    static IResult Hata(string kod, string mesaj, int http) =>
        Results.Json(new { Durum = "hata", Hata = new { Kod = kod, Mesaj = mesaj } }, VyAyar.Json, statusCode: http);

    // NE İŞE YARAR: Servisi kurar.
    //   kayitlar: ana kayıt tablosu (Program.cs kurar; testler içine bakabilsin diye dışarıdan verilir).
    //   dinle: hangi adres ve kapıdan dinleneceği (Program.cs ve testler belirler).
    public static WebApplication Olustur(VyAyar ayar, KayitTablosu<Cagri> kayitlar,
                                         Action<KestrelServerOptions> dinle)
    {
        string kok = VyAyar.KokBul();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = Path.Combine(kok, "Vy"),
            WebRootPath = "wwwroot",
        });
        builder.WebHost.ConfigureKestrel(dinle);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);       // istek kayıtları tutulmaz
        var app = builder.Build();

        app.MapGet("/", () => Results.File(Path.Combine(app.Environment.WebRootPath, "arayan.html"),
                                           "text/html; charset=utf-8"));

        app.MapGet("/saglik", () =>
            Results.Json(new { Durum = "hazir", ayar.Cagri.EnUzunMetin }, VyAyar.Json));

        app.MapPost("/konum", (KonumIstegi k) =>
            Results.Json(Konum.Degerlendir(k.Lat, k.Lon, k.Dogruluk, ayar.Konum), VyAyar.Json));

        // NE İŞE YARAR: Çağrıyı alır: biçim → konum kontrolü → metin kontrolü → ana kayıt tablosu → numara.
        // Gövde elle okunur: biçim bozuksa da cevap bizim hata biçimimizde olsun ve metni içermesin.
        app.MapPost("/cagri", async (HttpRequest istek, CancellationToken iptal) =>
        {
            CagriIstegi? c = null;
            try
            {
                if (istek.HasJsonContentType())
                    c = await istek.ReadFromJsonAsync<CagriIstegi>(VyAyar.Json, iptal);
            }
            catch (JsonException) { }
            if (c is null)
                return Hata("gecersiz_istek", "Çağrı bilgisi okunamadı", 400);

            var k = Konum.Degerlendir(c.Lat, c.Lon, c.Dogruluk, ayar.Konum);
            if (k.Durum == "disarida")
                return Results.Json(new { Durum = "elendi", Konum = k, k.Mesaj }, VyAyar.Json, statusCode: 403);

            string metin = (c.Metin ?? "").Trim();
            if (metin.Length == 0)
                return Hata("bos_metin", "Ne olduğunu yazın", 400);
            if (metin.Length > ayar.Cagri.EnUzunMetin)
                return Hata("cok_uzun", $"Metin en fazla {ayar.Cagri.EnUzunMetin} harf olabilir", 400);

            bool konumGecerli = k.Durum == "icerde";            // geçersiz koordinat kayda girmesin
            var cagri = new Cagri(DateTimeOffset.Now, metin,
                                  konumGecerli ? c.Lat : null, konumGecerli ? c.Lon : null, k);
            int no;
            lock (kayitlar)                                // aynı anda gelen iki çağrı aynı numarayı almasın
                no = kayitlar.Ekle(cagri);

            return Results.Json(new { Durum = "alindi", CagriId = Cagri.NumaraYazisi(no), Metin = metin, Konum = k },
                                VyAyar.Json);
        });

        return app;
    }
}
