namespace Vy.Sunucu.Modeller;

public enum BirimTuru { Ambulans, Polis, Itfaiye }

/// <summary>Olay türünün ekranda yazan adı ve gereken birim türleri (belge 3.2.4).</summary>
public sealed record OlayTuru(string Kod, string Ad, BirimTuru[] Gereken);

public static class OlayTurleri
{
    private const BirimTuru A = BirimTuru.Ambulans, P = BirimTuru.Polis, I = BirimTuru.Itfaiye;

    public static readonly BirimTuru[] HepsiBirim = [A, P, I];

    public static readonly OlayTuru[] Hepsi =
    [
        new("kalp_krizi", "Kalp krizi", [A]),
        new("nefes_darligi", "Nefes darlığı", [A]),
        new("bilinc_kaybi", "Bilinç kaybı", [A]),
        new("dusme_yaralanma", "Düşme, yaralanma", [A]),
        new("hipotermi", "Donma, hipotermi", [A]),
        new("dogum", "Doğum", [A]),
        new("ilac_zehirlenmesi", "İlaç zehirlenmesi", [A]),
        new("hirsizlik", "Hırsızlık", [P]),
        new("kavga", "Kavga", [P]),
        new("gurultu", "Gürültü", [P]),
        new("kayip_kisi", "Kayıp kişi", [P]),
        new("trafik_kazasi", "Trafik kazası", [A, P]),
        new("silahli_saldiri", "Silahlı saldırı", [A, P]),
        new("yangin", "Yangın", [A, I]),
        new("soba_zehirlenmesi", "Soba zehirlenmesi", [A, I]),
        new("cig", "Çığ, göçük", [A, I]),
        new("sikismali_kaza", "Sıkışmalı kaza", [A, P, I]),
        new("acil_degil", "Acil değil", []),
    ];

    public static OlayTuru? Bul(string? kod)
    {
        foreach (var t in Hepsi)
            if (t.Kod == kod) return t;
        return null;
    }

    public static string Ad(BirimTuru t) => t switch { A => "Ambulans", P => "Polis", _ => "İtfaiye" };
}
