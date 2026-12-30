using System.Net;
using System.Text;
using System.Text.Json;

namespace Vy.Testler;

/// <summary>BOM servisinin yerine geçer; cevaplar sözleşme 1.6 biçimindedir. Metne göre ne döneceğini test belirler.</summary>
public sealed class SahteBom(Func<string, (string Tur, int Puan)> cevap) : HttpMessageHandler
{
    public volatile bool Acik = true;
    public volatile int CevapsizKalacak;           // kaç istek süre aşımına uğrasın
    public int Istek;
    public readonly List<string> Govdeler = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage i, CancellationToken dur)
    {
        if (!Acik) throw new HttpRequestException("bağlantı reddedildi");
        if (i.RequestUri!.AbsolutePath == "/saglik") return Json(new { durum = "hazir" });
        Interlocked.Increment(ref Istek);
        var govde = await i.Content!.ReadAsStringAsync(dur);
        lock (Govdeler) Govdeler.Add(govde);
        if (CevapsizKalacak > 0) { CevapsizKalacak--; throw new TaskCanceledException("süre aşımı"); }
        using var d = JsonDocument.Parse(govde);
        var (tur, puan) = cevap(d.RootElement.GetProperty("metin").GetString()!);
        return Json(new { cagri_id = d.RootElement.GetProperty("cagri_id").GetString(), durum = "tamam", olay_turu = tur, anlam_puani = puan, cevrim_sayisi = 869, hesaplayan = "simulator" });
    }

    private static HttpResponseMessage Json(object o) => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(o), Encoding.UTF8, "application/json") };
}
