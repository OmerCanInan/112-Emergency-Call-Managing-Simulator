// VY testleri (konum kuralları + servis uçları + veri yapıları).
//
// Çalıştırma (depo kökünde):  dotnet run --project Vy.Testler

using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Vy;
using Vy.Motor;
using Vy.Servis;
using Vy.VeriYapilari;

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

// ---------------------------------------------------------------- servis
var kayitlar = new KayitTablosu<Cagri>();
var app = Uygulama.Olustur(ayar, kayitlar, o => o.Listen(IPAddress.Loopback, 0));
await app.StartAsync();
var ist = new HttpClient { BaseAddress = new Uri(app.Urls.First() + "/") };

static async Task<JsonElement> Govde(HttpResponseMessage r) => JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
static async Task<string?> HataKodu(HttpResponseMessage r) => (await Govde(r)).GetProperty("hata").GetProperty("kod").GetString();
Task<HttpResponseMessage> Gonder(string? metin, (double, double)? yer = null) =>
    ist.PostAsJsonAsync("cagri", new { metin, lat = yer?.Item1, lon = yer?.Item2, dogruluk = yer is null ? (double?)null : 20 });

const string METIN = "Babam göğsünü tutup yere yığıldı";
var r = await ist.GetAsync("");
Kontrol("GET / → arayan sayfası", r.IsSuccessStatusCode && (await r.Content.ReadAsStringAsync()).Contains("112"));
var g = await Govde(await ist.GetAsync("saglik"));
Kontrol($"GET /saglik → hazir, en_uzun_metin: {g.GetProperty("en_uzun_metin")}",
        g.GetProperty("durum").GetString() == "hazir" && g.GetProperty("en_uzun_metin").GetInt32() == ayar.Cagri.EnUzunMetin);
g = await Govde(await ist.PostAsJsonAsync("konum", new { lat = 39.9, lon = 41.244, dogruluk = 20 }));
Kontrol("POST /konum → içerde", g.GetProperty("durum").GetString() == "icerde");

r = await Gonder($"  {METIN}\n", ataturkUni);
g = await Govde(r);
Kontrol($"çağrı alındı: {g.GetProperty("cagri_id")} · '{g.GetProperty("metin")}' (baştaki ve sondaki boşluk silindi)",
        r.StatusCode == HttpStatusCode.OK && g.GetProperty("durum").GetString() == "alindi"
        && g.GetProperty("cagri_id").GetString() == "C000001" && g.GetProperty("metin").GetString() == METIN);
Kontrol("çağrı ana kayıt tablosuna yazıldı: kayitlar[1] → metin ve konum",
        kayitlar.Bul(1) is { } kayit1 && kayit1.Metin == METIN && kayit1.Lat == ataturkUni.Item1 && kayit1.Konum.Durum == "icerde");
r = await Gonder(METIN);
g = await Govde(r);
Kontrol("konumsuz çağrı elenmiyor, numarası artıyor (C000002), konum 'yok'",
        r.IsSuccessStatusCode && g.GetProperty("cagri_id").GetString() == "C000002" && g.GetProperty("konum").GetProperty("durum").GetString() == "yok");
Kontrol("konumsuz çağrının kaydında koordinat yok", kayitlar.Bul(2) is { Lat: null, Lon: null });
r = await Gonder(METIN, istanbul);
g = await Govde(r);
Kontrol($"Erzurum dışı çağrı elendi (403): '{g.GetProperty("mesaj").GetString()![..40]}…'",
        r.StatusCode == HttpStatusCode.Forbidden && g.GetProperty("durum").GetString() == "elendi");
r = await Gonder("  \n ", ataturkUni);
Kontrol("yalnızca boşluk → 400 bos_metin", r.StatusCode == HttpStatusCode.BadRequest && await HataKodu(r) == "bos_metin");
r = await Gonder(null, ataturkUni);
Kontrol("metin alanı yok → 400 bos_metin", r.StatusCode == HttpStatusCode.BadRequest && await HataKodu(r) == "bos_metin");
r = await Gonder(new string('a', ayar.Cagri.EnUzunMetin + 1), ataturkUni);
Kontrol("sınırdan 1 harf uzun metin → 400 cok_uzun", r.StatusCode == HttpStatusCode.BadRequest && await HataKodu(r) == "cok_uzun");
foreach (var (ad, bozuk) in new[] { ("bozuk JSON", "{\"metin\": \"nefes alamıyor"), ("boş gövde", "null"), ("yanlış tür", "{\"metin\": 5}") })
{
    r = await ist.PostAsync("cagri", new StringContent(bozuk, Encoding.UTF8, "application/json"));
    var govde = await r.Content.ReadAsStringAsync();
    Kontrol($"{ad} → 400 gecersiz_istek, cevapta metin yok",
            r.StatusCode == HttpStatusCode.BadRequest && govde.Contains("gecersiz_istek") && !govde.Contains("nefes"));
}
r = await ist.PostAsync("cagri", new StringContent(METIN, Encoding.UTF8, "text/plain"));
Kontrol("JSON olmayan istek → 400 gecersiz_istek", r.StatusCode == HttpStatusCode.BadRequest && await HataKodu(r) == "gecersiz_istek");
Kontrol("elenen ve hatalı çağrılar tabloya girmedi (adet 2)", kayitlar.Adet == 2);
r = await Gonder(new string('a', ayar.Cagri.EnUzunMetin), ataturkUni);
Kontrol("tam sınırdaki metin alınıyor (C000003)", r.IsSuccessStatusCode && kayitlar.Adet == 3);

var esZamanli = await Task.WhenAll(Enumerable.Range(0, 50).Select(async _ =>
    (await Govde(await Gonder(METIN, ataturkUni))).GetProperty("cagri_id").GetString()));
Kontrol($"50 eşzamanlı çağrı: numaralar birbirinden farklı (C000004…C000053), tabloda {kayitlar.Adet} kayıt, hepsi bulunuyor",
        esZamanli.Distinct().Count() == 50 && kayitlar.Adet == 53
        && Enumerable.Range(1, 53).All(no => kayitlar.Bul(no) is not null));
await app.StopAsync();

// ---------------------------------------------------------------- veri yapıları
VeriYapisiTestleri.Calistir(Kontrol);

Console.WriteLine(hata == 0 ? "\nHEPSİ GEÇTİ" : $"\n{hata} HATA");
return hata == 0 ? 0 : 1;
