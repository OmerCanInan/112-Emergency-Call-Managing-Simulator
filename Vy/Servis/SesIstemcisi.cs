// Python ses servisine (Whisper) bağlanan istemci.
//
// Akıştaki yeri:  arayan sayfası ── ses ──► C# /cagri ──► [HttpSesCevirici] ──POST /cevir──► Python (8300)
//
// "interface" C'deki fonksiyon işaretçisi tablosuna benzer: "bu işi yapan herhangi biri".
// Gerçek çalışmada HttpSesCevirici, testlerde sahte bir çevirici takılır; servis farkı bilmez.

using System.Net.Http.Headers;
using System.Text.Json;

namespace Vy.Servis;

public record SesSonucu(string Metin, double SesSn, int IslemeMs, double Guven, string Cihaz);

// Ses servisinin döndürdüğü ya da ona ulaşılamadığında oluşan hata. Kod ve mesaj arayana gider;
// içinde çağrı metni bulunmaz.
public class SesServisiHatasi(string kod, string mesaj, int http) : Exception(mesaj)
{
    public string Kod { get; } = kod;
    public int Http { get; } = http;
}

public interface ISesCevirici
{
    Task<SesSonucu> CevirAsync(byte[] ses, string dosyaAdi, string icerikTuru, CancellationToken iptal);
    Task<string> SaglikAsync(CancellationToken iptal);   // "hazir" | "yukleniyor" | "model_yok" | "ulasilamiyor"
}

public class HttpSesCevirici(string adres, TimeSpan zamanSiniri) : ISesCevirici
{
    readonly HttpClient istemci = new() { BaseAddress = new Uri(adres), Timeout = zamanSiniri };

    public async Task<SesSonucu> CevirAsync(byte[] ses, string dosyaAdi, string icerikTuru, CancellationToken iptal)
    {
        using var form = new MultipartFormDataContent();
        var parca = new ByteArrayContent(ses);
        parca.Headers.ContentType = MediaTypeHeaderValue.Parse(string.IsNullOrEmpty(icerikTuru) ? "application/octet-stream" : icerikTuru);
        form.Add(parca, "ses", dosyaAdi);

        HttpResponseMessage cevap;
        try
        {
            cevap = await istemci.PostAsync("cevir", form, iptal);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            throw new SesServisiHatasi("ses_servisi_yok", "Ses servisine ulaşılamadı; çağrı karşılayıcı elle yazacak", 503);
        }

        var govde = await cevap.Content.ReadAsStringAsync(iptal);
        if (!cevap.IsSuccessStatusCode)
        {
            // Python'un hata biçimi: {"durum": "hata", "hata": {"kod": ..., "mesaj": ...}}
            try
            {
                var h = JsonDocument.Parse(govde).RootElement.GetProperty("hata");
                throw new SesServisiHatasi(h.GetProperty("kod").GetString()!, h.GetProperty("mesaj").GetString()!, (int)cevap.StatusCode);
            }
            catch (Exception e) when (e is not SesServisiHatasi)
            {
                throw new SesServisiHatasi("cevrilemedi", "Ses metne çevrilemedi; çağrı karşılayıcı elle yazacak", 500);
            }
        }
        return JsonSerializer.Deserialize<SesSonucu>(govde, VyAyar.Json)
               ?? throw new SesServisiHatasi("cevrilemedi", "Ses servisinin cevabı okunamadı", 500);
    }

    public async Task<string> SaglikAsync(CancellationToken iptal)
    {
        try
        {
            var govde = await istemci.GetStringAsync("saglik", iptal);
            return JsonDocument.Parse(govde).RootElement.GetProperty("durum").GetString() ?? "ulasilamiyor";
        }
        catch (Exception)
        {
            return "ulasilamiyor";
        }
    }
}
