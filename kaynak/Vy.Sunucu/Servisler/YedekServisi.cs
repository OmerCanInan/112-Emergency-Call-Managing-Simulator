using System.Text.Json;
using Vy.Sunucu.Modeller;
using Vy.Sunucu.Motor;

namespace Vy.Sunucu.Servisler;

/// <summary>Yedekteki tek çağrı ve açtığı olayın durumu. Olay numarası çağrı numarasıyla aynıdır.</summary>
public sealed record YedekCagri(int No, DateTimeOffset Zaman, string Telefon, string Metin, double? Enlem, double? Boylam, bool Belirsiz,
    string? Tur, int? AnlamPuani, int Katildigi, bool ElleAyrildi);
public sealed record YedekBirim(string Ad, BirimDurumu Durum, int OlayNo, int AtandigiOlay);
public sealed record Yedek(int Surum, DateTimeOffset Saat, int Okunan, int SonNo, YedekCagri[] Cagrilar, YedekBirim[] Birimler);

/// <summary>
/// NE İŞE YARAR: Açık olayların çağrılarını calisma/acik_cagrilar.json dosyasına yazar ve açılışta geri okur.
/// Kapanan olayın çağrıları yedeğe girmez; böylece metinleri dosyadan da silinir.
/// Yeni yedek önce ayrı dosyaya yazılır, tamamlanınca eskisinin yerine geçer: elektrik kesilse de bir önceki yedek sağlam kalır.
/// </summary>
public sealed class YedekServisi
{
    private const int Surum = 1;
    private readonly string _yol, _gecici;

    public YedekServisi(string klasor)
    {
        Directory.CreateDirectory(klasor);
        (_yol, _gecici) = (Path.Combine(klasor, "acik_cagrilar.json"), Path.Combine(klasor, "acik_cagrilar.yeni.json"));
    }

    /// <summary>Kilit içinde çağrılır: yalnızca kopya alır, diske yazmaz.</summary>
    public static Yedek Kopyala(Depo depo, int okunan)
    {
        var (c, adet) = (new YedekCagri[depo.Cagrilar.Sayi], 0);
        for (var i = 1; i <= depo.Cagrilar.Sayi; i++)
        {
            var (k, o) = (depo.Cagrilar[i], depo.Olaylar[i]);
            if (depo.Olaylar[k.OlayNo].Kapali) continue;
            c[adet++] = new(k.No, k.Zaman, k.Telefon, k.Metin, k.Enlem, k.Boylam, k.KonumBelirsiz, k.Tur, k.AnlamPuani, o.KatildigiOlay, o.ElleAyrildi);
        }
        var (b, dolu) = (new YedekBirim[depo.Birimler.Sayi], 0);
        for (var i = 1; i <= depo.Birimler.Sayi; i++)
            if (depo.Birimler[i] is { OlayNo: > 0 } u) b[dolu++] = new(u.Ad, u.Durum, u.OlayNo, u.AtandigiOlay);
        return new(Surum, depo.Saat.Simdi, okunan, depo.Cagrilar.Sayi, c[..adet], b[..dolu]);
    }

    public void Yaz(Yedek y)
    {
        using (var d = new FileStream(_gecici, FileMode.Create))
        {
            JsonSerializer.Serialize(d, y, Json.Ayar);
            d.Flush(true);
        }
        File.Move(_gecici, _yol, true);
    }

    /// <summary>Yedek yoksa null. Okunamıyorsa dosya kenara alınır, silinmez.</summary>
    public (Yedek? Yedek, string? Sorun) Oku()
    {
        if (!File.Exists(_yol)) return (null, null);
        try
        {
            var y = Json.Oku<Yedek>(_yol);
            if (y.Surum == Surum) return (y, null);
        }
        catch (Exception h) when (h is JsonException or InvalidDataException) { }
        var kenar = _yol + ".okunamadi";
        File.Move(_yol, kenar, true);
        return (null, $"Açık çağrı yedeği okunamadı; dosya {Path.GetFileName(kenar)} adıyla saklandı.");
    }
}
