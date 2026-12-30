namespace Vy.Testler;

/// <summary>Küçük test yardımcısı: her denetim bir satırdır, sonunda kaçının geçtiği yazar.</summary>
public static class Denetim
{
    public static int Gecen { get; private set; }
    public static int Kalan { get; private set; }
    public static int Bilinen { get; private set; }

    public static void Baslik(string ad) => Console.WriteLine($"\n== {ad}");

    public static void Dogru(string ad, bool kosul, string ek = "")
    {
        if (kosul) Gecen++; else Kalan++;
        Console.WriteLine($"  {(kosul ? "GEÇTİ" : "KALDI")}  {ad}{(ek == "" ? "" : "  → " + ek)}");
    }

    /// <summary>Hedefe ulaşmadığı bilinen ve belgede (4.3) nedeni yazan test. Gizlenmez, ayrıca sayılır; bir gün geçerse yine yazar.</summary>
    public static void BilinenEksik(string ad, bool kosul, string ek)
    {
        if (kosul) { Dogru(ad, true, ek); return; }
        Bilinen++;
        Console.WriteLine($"  KALDI (bilinen eksik)  {ad}  → {ek}");
    }

    public static void Esit<T>(string ad, T beklenen, T bulunan) =>
        Dogru(ad, EqualityComparer<T>.Default.Equals(beklenen, bulunan), $"{bulunan}{(EqualityComparer<T>.Default.Equals(beklenen, bulunan) ? "" : $" (beklenen {beklenen})")}");

    public static void HataVerir(string ad, Action is_)
    {
        try { is_(); } catch (Exception) { Dogru(ad, true); return; }
        Dogru(ad, false, "hata vermedi");
    }
}
