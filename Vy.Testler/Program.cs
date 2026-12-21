// VY testleri (konum kuralları + servis uçları + Python ses servisine iletim).
//
// Çalıştırma (depo kökünde):  dotnet run --project Vy.Testler
// Gerçek model kullanılmaz: ses servisinin yerine sahte çeviriciler ve sahte bir HTTP servisi konur.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Vy;
using Vy.Motor;
using Vy.Servis;
using Vy.Yapilar;

int hata = 0;
void Kontrol(string ad, bool kosul)
{
    Console.WriteLine((kosul ? "TAMAM  " : "HATA   ") + ad);
    if (!kosul) hata++;
}

var ayar = VyAyar.Yukle();
(double, double) ataturkUni = (39.9000, 41.2440), istanbul = (41.0082, 28.9784);

// ---------------------------------------------------------------- konum kuralları
var k = Konum.Degerlendir(ataturkUni.Item1, ataturkUni.Item2, 25, ayar.Konum);
Kontrol($"Erzurum içi, ±25 m → içerde, belirsiz değil ('{k.Mesaj}')", k.Durum == "icerde" && !k.Belirsiz);
k = Konum.Degerlendir(ataturkUni.Item1, ataturkUni.Item2, 900, ayar.Konum);
Kontrol($"Erzurum içi, ±900 m → içerde ama belirsiz ('{k.Mesaj}')", k.Durum == "icerde" && k.Belirsiz);
k = Konum.Degerlendir(istanbul.Item1, istanbul.Item2, 10, ayar.Konum);
Kontrol("İstanbul → dışarıda (elenir)", k.Durum == "disarida");
k = Konum.Degerlendir(null, null, null, ayar.Konum);
Kontrol("konum yok → elenmez, 'yok' ve belirsiz", k.Durum == "yok" && k.Belirsiz);
k = Konum.Degerlendir(95, 41.2, 10, ayar.Konum);
Kontrol("geçersiz enlem (95) → 'yok' (çağrı yine alınır)", k.Durum == "yok");

var cagrilar = JsonDocument.Parse(File.ReadAllText(Path.Combine(VyAyar.KokBul(), "veri", "test_cagrilari.json")))
                           .RootElement.GetProperty("cagrilar");
int icerde = 0, toplam = 0;
foreach (var c in cagrilar.EnumerateArray())
{
    toplam++;
    var kn = c.GetProperty("konum");
    if (Konum.Degerlendir(kn.GetProperty("lat").GetDouble(), kn.GetProperty("lon").GetDouble(), 10, ayar.Konum).Durum == "icerde")
        icerde++;
}
Kontrol($"test çağrılarının {toplam} konumunun hepsi hizmet alanında ({icerde}/{toplam})", icerde == toplam && toplam == 1000);

// ---------------------------------------------------------------- servis (sahte çevirici)
static async Task<(WebApplication app, HttpClient ist)> Baslat(VyAyar ayar, ISesCevirici c)
{
    var app = Uygulama.Olustur(ayar, c, o => o.Listen(IPAddress.Loopback, 0));
    await app.StartAsync();
    return (app, new HttpClient { BaseAddress = new Uri(app.Urls.First() + "/") });
}

static MultipartFormDataContent Form(byte[] ses, (double, double)? yer = null)
{
    var f = new MultipartFormDataContent();
    var p = new ByteArrayContent(ses);
    p.Headers.ContentType = new("audio/webm");
    f.Add(p, "ses", "ses.webm");
    if (yer is (double lat, double lon))
    {
        f.Add(new StringContent(lat.ToString(System.Globalization.CultureInfo.InvariantCulture)), "lat");
        f.Add(new StringContent(lon.ToString(System.Globalization.CultureInfo.InvariantCulture)), "lon");
        f.Add(new StringContent("20"), "dogruluk");
    }
    return f;
}

static async Task<JsonElement> Govde(HttpResponseMessage r) => JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;

byte[] SES = [0x1A, 0x45, 0xDF, 0xA3, 1, 2, 3];
var sahte = new SahteCevirici();
var (app1, ist) = await Baslat(ayar, sahte);

var r = await ist.GetAsync("");
Kontrol("GET / → arayan sayfası", r.IsSuccessStatusCode && (await r.Content.ReadAsStringAsync()).Contains("112"));
var g = await Govde(await ist.GetAsync("saglik"));
Kontrol($"GET /saglik → hazir, ses: {g.GetProperty("ses")}, en_uzun_sn: {g.GetProperty("en_uzun_sn")}",
        g.GetProperty("durum").GetString() == "hazir" && g.GetProperty("en_uzun_sn").GetInt32() == ayar.Ses.EnUzunSn);
g = await Govde(await ist.PostAsJsonAsync("konum", new { lat = 39.9, lon = 41.244, dogruluk = 20 }));
Kontrol("POST /konum → içerde", g.GetProperty("durum").GetString() == "icerde");

r = await ist.PostAsync("cagri", Form(SES, ataturkUni));
g = await Govde(r);
Kontrol($"çağrı alındı: {g.GetProperty("cagri_id")} · '{g.GetProperty("metin")}'",
        r.StatusCode == HttpStatusCode.OK && g.GetProperty("durum").GetString() == "alindi" && g.GetProperty("cagri_id").GetString() == "C000001");
Kontrol("ses çeviriciye olduğu gibi gitti (diske yazılmadan)", sahte.Gelen.Count == 1 && sahte.Gelen[0].SequenceEqual(SES));
r = await ist.PostAsync("cagri", Form(SES));
g = await Govde(r);
Kontrol("konumsuz çağrı elenmiyor, numarası artıyor (C000002), konum 'yok'",
        r.IsSuccessStatusCode && g.GetProperty("cagri_id").GetString() == "C000002" && g.GetProperty("konum").GetProperty("durum").GetString() == "yok");
r = await ist.PostAsync("cagri", Form(SES, istanbul));
g = await Govde(r);
Kontrol($"Erzurum dışı çağrı elendi (403) ve çeviriye gitmedi: '{g.GetProperty("mesaj").GetString()![..40]}…'",
        r.StatusCode == HttpStatusCode.Forbidden && g.GetProperty("durum").GetString() == "elendi" && sahte.Gelen.Count == 2);
r = await ist.PostAsync("cagri", Form([]));
Kontrol("boş ses → bos_ses", r.StatusCode == HttpStatusCode.BadRequest && (await Govde(r)).GetProperty("hata").GetProperty("kod").GetString() == "bos_ses");
r = await ist.PostAsync("cagri", Form(new byte[ayar.Ses.EnBuyukBayt + 1]));
Kontrol("çok büyük ses → cok_buyuk", r.StatusCode == HttpStatusCode.BadRequest && (await Govde(r)).GetProperty("hata").GetProperty("kod").GetString() == "cok_buyuk");
await app1.StopAsync();

var (app2, ist2) = await Baslat(ayar, new BozukCevirici());
r = await ist2.PostAsync("cagri", Form(SES, ataturkUni));
var metin = await r.Content.ReadAsStringAsync();
Kontrol("çeviri hatası → 500 cevrilemedi, hata mesajında metin yok",
        r.StatusCode == HttpStatusCode.InternalServerError && metin.Contains("cevrilemedi") && !metin.Contains("nefes"));
await app2.StopAsync();

// ---------------------------------------------------------------- Python ses servisine iletim (HTTP)
// Python servisinin yerine aynı uçları taklit eden küçük bir servis açılır.
var pyKurucu = WebApplication.CreateBuilder();
pyKurucu.Logging.SetMinimumLevel(LogLevel.Warning);
var sahtePy = pyKurucu.Build();
sahtePy.Urls.Add("http://127.0.0.1:0");
string pyDurum = "hazir";
sahtePy.MapGet("/saglik", () => Results.Json(new { durum = pyDurum, cihaz = "cuda" }));
sahtePy.MapPost("/cevir", async (HttpRequest q) =>
{
    var f = await q.ReadFormAsync();
    if (pyDurum != "hazir")
        return Results.Json(new { durum = "hata", hata = new { kod = "model_yok", mesaj = "Ses sistemi hazırlanıyor" } }, statusCode: 503);
    return Results.Json(new { metin = $"{f.Files["ses"]!.Length} bayt alındı", ses_sn = 3.4, isleme_ms = 755, guven = 0.7, cihaz = "cuda" });
});
await sahtePy.StartAsync();
var gercek = new HttpSesCevirici(sahtePy.Urls.First() + "/", TimeSpan.FromSeconds(5));
var (app3, ist3) = await Baslat(ayar, gercek);
g = await Govde(await ist3.PostAsync("cagri", Form(SES, ataturkUni)));
Kontrol($"HTTP iletim: ses Python'a gitti, cevap döndü ('{g.GetProperty("metin")}', {g.GetProperty("isleme_ms")} ms, {g.GetProperty("cihaz")})",
        g.GetProperty("metin").GetString() == $"{SES.Length} bayt alındı" && g.GetProperty("isleme_ms").GetInt32() == 755);
Kontrol("HTTP iletim: /saglik ses servisinin durumunu gösteriyor", (await Govde(await ist3.GetAsync("saglik"))).GetProperty("ses").GetString() == "hazir");
pyDurum = "yukleniyor";
r = await ist3.PostAsync("cagri", Form(SES, ataturkUni));
Kontrol("ses servisi model yüklerken → 503 model_yok (Python'un hatası aynen iletilir)",
        r.StatusCode == HttpStatusCode.ServiceUnavailable && (await Govde(r)).GetProperty("hata").GetProperty("kod").GetString() == "model_yok");
await sahtePy.StopAsync();
r = await ist3.PostAsync("cagri", Form(SES, ataturkUni));
Kontrol("ses servisi kapalı → 503 ses_servisi_yok",
        r.StatusCode == HttpStatusCode.ServiceUnavailable && (await Govde(r)).GetProperty("hata").GetProperty("kod").GetString() == "ses_servisi_yok");
Kontrol("ses servisi kapalı → /saglik 'ulasilamiyor'", (await Govde(await ist3.GetAsync("saglik"))).GetProperty("ses").GetString() == "ulasilamiyor");
await app3.StopAsync();

// ---------------------------------------------------------------- hash tablosu
Kontrol("FNV-1a bilinen değer: \"a\" → 0xE40C292C, \"\" → 0x811C9DC5",
        HashTablosu<int>.Fnv1a("a") == 0xE40C292C && HashTablosu<int>.Fnv1a("") == 0x811C9DC5);
var ht = new HashTablosu<string>();
ht.Ekle("C000001", "yangın");
ht.Ekle("C000002", "kaza");
ht.Ekle("C000001", "yangın (güncel)");
Kontrol("ekle + bul + güncelle: aynı anahtar ikinci kez eklenince değeri değişir, adet 2",
        ht.Bul("C000001", out var d1) && d1 == "yangın (güncel)" && ht.Adet == 2);
Kontrol("olmayan anahtar bulunmuyor", !ht.Bul("C999999", out _));
Kontrol("sil: silinen bulunmuyor, diğeri duruyor, adet 1",
        ht.Sil("C000002") && !ht.Bul("C000002", out _) && ht.Bul("C000001", out _) && ht.Adet == 1 && !ht.Sil("C000002"));

var buyuk = new HashTablosu<int>();
for (int i = 1; i <= 10_000; i++) buyuk.Ekle($"C{i:D6}", i);
bool hepsi = true;
for (int i = 1; i <= 10_000; i++) hepsi &= buyuk.Bul($"C{i:D6}", out var v) && v == i;
Kontrol($"10.000 kayıt: büyütmeden sonra hepsi yerinde · {buyuk.CekmeceSayisi} çekmece, {buyuk.BuyutmeSayisi} büyütme, en uzun zincir {buyuk.EnUzunZincir()}",
        hepsi && buyuk.Adet == 10_000 && buyuk.CekmeceSayisi == 16_384 && buyuk.Adet <= HashTablosu<int>.EnFazlaDoluluk * buyuk.CekmeceSayisi);
buyuk.SayaclariSifirla();
for (int i = 1; i <= 10_000; i++) buyuk.Bul($"C{i:D6}", out _);
Kontrol($"10.000 aramada arama başına ortalama {(double)buyuk.Karsilastirma / 10_000:F2} karşılaştırma (O(1))",
        buyuk.Karsilastirma < 2 * 10_000);

var dar = new HashTablosu<int>(4, buyusun: false);           // 4 çekmece, büyümez: zorla çakışma
for (int i = 0; i < 100; i++) dar.Ekle($"K{i}", i);
bool darHepsi = true;
for (int i = 0; i < 100; i++) darHepsi &= dar.Bul($"K{i}", out var v) && v == i;
for (int i = 0; i < 100; i += 2) darHepsi &= dar.Sil($"K{i}");
for (int i = 0; i < 100; i++) darHepsi &= dar.Bul($"K{i}", out _) == (i % 2 == 1);
Kontrol($"çakışma: 4 çekmecede 100 kayıt (en uzun zincir {dar.EnUzunZincir()}), ekle/bul/sil zincirin her yerinde doğru",
        darHepsi && dar.Adet == 50);

Console.WriteLine(hata == 0 ? "\nHEPSİ GEÇTİ" : $"\n{hata} HATA");
return hata == 0 ? 0 : 1;

class SahteCevirici : ISesCevirici
{
    public List<byte[]> Gelen { get; } = [];
    public Task<SesSonucu> CevirAsync(byte[] ses, string dosyaAdi, string icerikTuru, CancellationToken iptal)
    {
        Gelen.Add(ses);
        return Task.FromResult(new SesSonucu("Babam göğsünü tutup yere yığıldı", 4.2, 5, 0.9, "sahte"));
    }
    public Task<string> SaglikAsync(CancellationToken iptal) => Task.FromResult("hazir");
}

class BozukCevirici : SahteCevirici, ISesCevirici
{
    // hata içinde metin olsa bile dışarı sızmamalı
    public new Task<SesSonucu> CevirAsync(byte[] ses, string dosyaAdi, string icerikTuru, CancellationToken iptal) =>
        throw new InvalidOperationException("Babam nefes alamıyor");
}
