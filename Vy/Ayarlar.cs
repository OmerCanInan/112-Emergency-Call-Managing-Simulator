// Ayarlar: depo kökündeki ayarlar/vy.json (Python ses servisiyle ortak dosya).
// JSON'daki "belirsiz_esik_m" gibi adlar, C#'taki BelirsizEsikM özelliğine kendiliğinden eşlenir
// (SnakeCaseLower adlandırma kuralı). JSON'da olup burada olmayan alanlar (ör. "model") yok sayılır.
//
// C'den farkı: "record", alanları bir kez kurulup değişmeyen küçük bir struct gibidir;
// eşitlik karşılaştırması ve yazdırma kendiliğinden gelir.

using System.Text.Encodings.Web;
using System.Text.Json;

namespace Vy;

public record SinirKutusu(double Guney, double Bati, double Kuzey, double Dogu);

public record KonumAyari(SinirKutusu SinirKutusu, double BelirsizEsikM, string DisaridaMesaji, string KonumsuzMesaji);

public record ServisAyari(string Adres, int Kapi, string AgAdresi, string Sertifika, string Anahtar,
                          string SesServisi, int SesZamanSiniriSn);

public record SesAyari(int EnUzunSn, long EnBuyukBayt);

public record VyAyar(ServisAyari Servis, SesAyari Ses, KonumAyari Konum)
{
    // JSON okurken ve yazarken ortak kurallar: alan adları küçük_harf_alt_çizgi, Türkçe harfler kaçışsız.
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // NE İŞE YARAR: Depo kökünü bulur (içinde ayarlar/vy.json olan ilk üst klasör).
    // Programın nereden çalıştırıldığından bağımsız olsun diye hem çalışma klasöründen hem
    // derlenmiş dosyanın klasöründen yukarı doğru arar.
    public static string KokBul()
    {
        foreach (var baslangic in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var klasor = new DirectoryInfo(baslangic);
            while (klasor != null)
            {
                if (File.Exists(Path.Combine(klasor.FullName, "ayarlar", "vy.json")))
                    return klasor.FullName;
                klasor = klasor.Parent;
            }
        }
        throw new FileNotFoundException("ayarlar/vy.json bulunamadı (depo kökünden çalıştırın)");
    }

    public static VyAyar Yukle(string? dosya = null)
    {
        dosya ??= Path.Combine(KokBul(), "ayarlar", "vy.json");
        return JsonSerializer.Deserialize<VyAyar>(File.ReadAllText(dosya), Json)
               ?? throw new InvalidDataException("vy.json okunamadı");
    }
}
