// Bir acil çağrının kaydı.
//
//   - Ana kayıt tablosunda tek kopya olarak durur; diğer yapılar (heap, KD-ağacı, listeler) yalnızca numarasını tutar.
//   - Numara kaydın içinde değil, tablodaki yerindedir: kayitlar[no].
//   - Gizlilik: yalnızca bellekte tutulur; diske ya da loga yazılmaz, program kapanınca silinir.
//   - Alanlar akış ilerledikçe eklenecek (puan, durum, bağlı çağrı…); şimdilik yalnızca elimizde olanlar.
//
// Lat/Lon yalnızca konum hizmet alanında ve geçerliyse doludur; aksi hâlde null.

namespace Vy.Motor;

public record Cagri(DateTimeOffset Zaman, string Metin, double? Lat, double? Lon, KonumSonucu Konum)
{
    // NE İŞE YARAR: 123 → "C000123" (ekranda ve arayana gösterilen biçim).
    public static string NumaraYazisi(int no) => $"C{no:D6}";
}
