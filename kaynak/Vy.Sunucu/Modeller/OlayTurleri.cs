namespace Vy.Sunucu.Modeller;

public enum BirimTuru { Ambulans, Polis, Itfaiye }

/// <summary>Olay türünün ekranda yazan adı ve gereken birim türleri (belge 3.2.4).</summary>
public sealed record OlayTuru(string Kod, string Ad, BirimTuru[] Birimler);

/// <summary>Tür listesi açılışta veri/ayarlar.json dosyasından bir kez okunur, sonra değişmez.</summary>
public static class OlayTurleri
{
    public const string AcilDegil = "acil_degil";
    public static readonly BirimTuru[] HepsiBirim = [BirimTuru.Ambulans, BirimTuru.Polis, BirimTuru.Itfaiye];

    public static OlayTuru[] Hepsi { get; private set; } = [];

    public static void Yukle(OlayTuru[] turler) => Hepsi = turler;

    public static OlayTuru? Bul(string? kod)
    {
        foreach (var t in Hepsi)
            if (t.Kod == kod) return t;
        return null;
    }

    public static string Ad(BirimTuru t) => t switch { BirimTuru.Ambulans => "Ambulans", BirimTuru.Polis => "Polis", _ => "İtfaiye" };

    public static string Adlar(BirimTuru[] turler)
    {
        var s = "";
        foreach (var t in turler) s += (s == "" ? "" : ", ") + Ad(t);
        return s;
    }
}
