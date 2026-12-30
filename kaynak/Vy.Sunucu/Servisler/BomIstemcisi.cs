using System.Text;
using System.Text.Json;
using Vy.Sunucu.Motor;

namespace Vy.Sunucu.Servisler;

public enum BomDurumu { Tamam, Reddedildi, CevapYok, Kapali }

public readonly record struct BomCevabi(BomDurumu Durum, string? Tur = null, int Puan = 0);

/// <summary>
/// NE İŞE YARAR: Çağrı metnini BOM servisine gönderir, olay türünü ve anlam puanını alır (sözleşme 1.6).
/// Yalnızca çağrı numarası ve metin gider; telefon ile konum gönderilmez. Adres bu bilgisayar dışında olamaz.
/// </summary>
public sealed class BomIstemcisi : IDisposable
{
    private readonly HttpClient _istemci;

    /// <summary>Testler gerçek ağ yerine kendi işleyicisini verir.</summary>
    public BomIstemcisi(Ayarlar ayar, HttpMessageHandler? isleyici = null)
    {
        var adres = new Uri(ayar.BomAdresi);
        if (!adres.IsLoopback) throw new InvalidOperationException("BOM adresi yalnızca bu bilgisayar olabilir; çağrı metni dışarı gönderilmez.");
        _istemci = new(isleyici ?? new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
        {
            BaseAddress = adres, Timeout = TimeSpan.FromSeconds(ayar.BomZamanSiniriSn), MaxResponseContentBufferSize = 64 * 1024,
        };
    }

    public async Task<bool> HazirMi(CancellationToken dur)
    {
        try
        {
            using var c = await _istemci.GetAsync("/saglik", dur);
            using var d = JsonDocument.Parse(await c.Content.ReadAsStringAsync(dur));
            return d.RootElement.GetProperty("durum").GetString() == "hazir";
        }
        catch (Exception h) when (Beklenen(h, dur)) { return false; }
    }

    public async Task<BomCevabi> Sor(int cagriNo, string metin, CancellationToken dur)
    {
        try
        {
            var istek = JsonSerializer.Serialize(new { cagri_id = $"C{cagriNo:00000}", metin });
            using var govde = new StringContent(istek, Encoding.UTF8, "application/json");
            using var c = await _istemci.PostAsync("/siniflandir", govde, dur);
            if ((int)c.StatusCode == 503) return new(BomDurumu.Kapali);
            if ((int)c.StatusCode == 400) return new(BomDurumu.Reddedildi);
            if (!c.IsSuccessStatusCode) return new(BomDurumu.CevapYok);
            using var d = JsonDocument.Parse(await c.Content.ReadAsStringAsync(dur));
            var k = d.RootElement;
            if (k.GetProperty("durum").GetString() != "tamam") return new(BomDurumu.CevapYok);
            return new(BomDurumu.Tamam, k.GetProperty("olay_turu").GetString(), Math.Clamp(k.GetProperty("anlam_puani").GetInt32(), 0, 100));
        }
        catch (HttpRequestException) { return new(BomDurumu.Kapali); }
        catch (Exception h) when (Beklenen(h, dur)) { return new(BomDurumu.CevapYok); }
    }

    // Süre aşımı ve bozuk cevap beklenen durumlardır; programın kapanması ise yukarı bildirilir.
    private static bool Beklenen(Exception h, CancellationToken dur) =>
        !dur.IsCancellationRequested && h is (HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException
            or System.Collections.Generic.KeyNotFoundException or FormatException);

    public void Dispose() => _istemci.Dispose();
}
