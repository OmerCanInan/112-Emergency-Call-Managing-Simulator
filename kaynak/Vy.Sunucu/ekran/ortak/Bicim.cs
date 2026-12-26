using System.Globalization;
using Vy.Sunucu.Modeller;

namespace Vy.Sunucu.Ekran.Ortak;

/// <summary>Ekranda ortak kullanılan yazı biçimleri.</summary>
public static class Bicim
{
    public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    // Sınırlar BOM belgesindeki aciliyet düzeyleriyle aynıdır: 75 ve üzeri, 45-74, 45'in altı.
    // Bekleme payı katılmaz: uzun bekleyen gürültü şikâyeti listede yükselir ama "Kritik" olmaz.
    public static (string Ad, string Sinif) Duzey(int puan) => puan switch
    {
        >= 75 => ("Kritik", "kritik"), >= 45 => ("Orta", "orta"), _ => ("Düşük", "dusuk"),
    };

    public static string Sayi(double d) => Math.Floor(d).ToString("0", Tr);
    public static string Saat(DateTimeOffset z) => z.ToString("HH.mm.ss", Tr);

    public static string Bekleme(int dk) => dk < 1 ? "yeni geldi" : dk < 60 ? $"{dk} dk bekliyor" : $"{dk / 60} sa {dk % 60} dk bekliyor";
    public static string Sure(int sn) => sn < 60 ? $"{sn} sn" : $"{sn / 60} dk {sn % 60} sn";

    public static string TurAdi(OlayOzeti o) => OlayTurleri.Bul(o.Tur)?.Ad ?? (o.Metin == "" ? "Metin yok" : "Tür bekleniyor");
    public static string Harf(BirimTuru t) => t switch { BirimTuru.Ambulans => "A", BirimTuru.Polis => "P", _ => "İ" };
    public static string Durum(BirimDurumu d) => d switch { BirimDurumu.Bosta => "boşta", BirimDurumu.Yolda => "yolda", _ => "olay yerinde" };

    public static string Svg(double d) => d.ToString("0", CultureInfo.InvariantCulture);
}
