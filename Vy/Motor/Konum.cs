// Arayanın konumu: hizmet alanında mı, ne kadar güvenilir?
//
// Kurallar (20 Ara kararları):
//   - Hizmet alanı dışındaki çağrı ELENİR; arayana mesaj gösterilir.
//   - Konum izni yoksa ya da konum alınamadıysa çağrı ELENMEZ; "konum yok" diye alınır
//     (gerçek 112'de de konumsuz çağrı reddedilmez, çağrı alıcı adresi sorar).
//   - GPS doğruluğu eşikten kötüyse (varsayılan ±500 m) çağrı alınır, "konum belirsiz" işareti konur.
//
// "double?" C'de olmayan bir şey: "ya bir sayı ya da hiç değer yok (null)". Konum gelmeyebileceği için.

using System.Globalization;

namespace Vy.Motor;

// Durum: "icerde" | "disarida" | "yok"
public record KonumSonucu(string Durum, bool Belirsiz, double? DogrulukM, string Mesaj);

public static class Konum
{
    // NE İŞE YARAR: Konumu değerlendirir.  O(1)
    public static KonumSonucu Degerlendir(double? lat, double? lon, double? dogrulukM, KonumAyari a)
    {
        if (lat is not double y || lon is not double x || double.IsNaN(y) || double.IsNaN(x)
            || y < -90 || y > 90 || x < -180 || x > 180)
            return new KonumSonucu("yok", true, null, a.KonumsuzMesaji);

        var s = a.SinirKutusu;
        if (y < s.Guney || y > s.Kuzey || x < s.Bati || x > s.Dogu)
            return new KonumSonucu("disarida", false, dogrulukM, a.DisaridaMesaji);

        bool belirsiz = dogrulukM is null || dogrulukM > a.BelirsizEsikM;
        string mesaj = dogrulukM is double d
            ? (belirsiz ? $"Konum belirsiz (±{Yuvarla(d)} m)" : $"Konum alındı (±{Yuvarla(d)} m)")
            : "Konum doğruluğu bilinmiyor";
        return new KonumSonucu("icerde", belirsiz, dogrulukM, mesaj);
    }

    static string Yuvarla(double d) => Math.Round(d).ToString(CultureInfo.InvariantCulture);
}
