using System.Text.Json.Serialization;
using Vy.Sunucu.Modeller;
using Vy.Sunucu.Motor;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Veri setinden sıradaki çağrıları okur, elle eklenen çağrıyı denetler ve ikisini de kayda hazır çağrıya çevirir (belge 3.4.1).
/// </summary>
public sealed class CagriGirisServisi(string dosya, Ayarlar ayar, PuanlamaServisi puanlama, AsilsizlikServisi asilsizlik, RotaServisi rota)
{
    public sealed record HamCagri(DateTimeOffset Zaman, string? Telefon, string? Metin, double? Enlem, double? Boylam, [property: JsonPropertyName("dogruluk_m")] double? Sapma);
    private sealed record HamDosya(HamCagri[] Cagrilar);

    private HamCagri[]? _ham;

    /// <summary>Dosya ilk yüklemede okunur; açılış beklemez.</summary>
    public HamCagri[] Ham => _ham ??= Json.Oku<HamDosya>(dosya).Cagrilar;

    public enum Red { Yok, AlanDisi, CokUzun }

    /// <summary>Veri setinden gelen çağrı: metni ya da konumu eksik olan da alınır; yalnızca kesin olarak alan dışındaki ve çok uzun olan alınmaz.</summary>
    public (Cagri? Cagri, Red Neden) Hazirla(HamCagri h)
    {
        var metin = h.Metin?.Trim() ?? "";
        if (metin.Length > ayar.EnUzunMetin) return (null, Red.CokUzun);
        var konum = h.Enlem != null && h.Boylam != null;
        var belirsiz = konum && h.Sapma > ayar.BelirsizMetre;
        if (konum && !belirsiz && !HaritaOlcu.AlanIcinde(h.Enlem!.Value, h.Boylam!.Value)) return (null, Red.AlanDisi);
        return (Olustur(h.Zaman, h.Telefon?.Trim() ?? "", metin, konum ? h.Enlem : null, konum ? h.Boylam : null, belirsiz), Red.Yok);
    }

    /// <summary>Elle eklenen çağrıda bir sorun varsa yönlendiriciye gösterilecek cümle, yoksa null.</summary>
    public string? Denetle(YeniCagri y)
    {
        var metin = y.Metin.Trim();
        if (metin == "") return "Çağrı metni boş olamaz.";
        if (metin.Length > ayar.EnUzunMetin) return $"Metin en fazla {Yazi(ayar.EnUzunMetin)} harf olabilir; şu an {Yazi(metin.Length)} harf.";
        if (y.Telefon.Length > 30) return "Telefon numarası çok uzun.";
        if ((y.Enlem == null) != (y.Boylam == null)) return "Enlem ve boylamın ikisini de yaz ya da ikisini de boş bırak.";
        if (y.Enlem != null && !HaritaOlcu.AlanIcinde(y.Enlem.Value, y.Boylam!.Value)) return "Konum hizmet alanının dışında. Haritanın içinden bir nokta seç.";
        return null;
    }

    public Cagri Hazirla(YeniCagri y, DateTimeOffset zaman) => Olustur(zaman, y.Telefon.Trim(), y.Metin.Trim(), y.Enlem, y.Boylam, false);

    /// <summary>Puan, asılsızlık ve kavşak burada bulunur; yedekten dönen çağrı da aynı yoldan geçer.</summary>
    public Cagri Olustur(DateTimeOffset zaman, string telefon, string metin, double? enlem, double? boylam, bool belirsiz)
    {
        var (puan, ifade) = puanlama.Puanla(metin);
        return new Cagri
        {
            Zaman = zaman, Telefon = telefon, Metin = metin, Enlem = enlem, Boylam = boylam, KonumBelirsiz = belirsiz, MetinYok = metin == "",
            KelimePuani = puan, Ifade = ifade, AsilsizOlabilir = asilsizlik.AsilsizOlabilir(metin),
            Kavsak = enlem == null ? -1 : rota.EnYakinKavsak(enlem.Value, boylam!.Value),
        };
    }

    private static string Yazi(int n) => n.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
}
