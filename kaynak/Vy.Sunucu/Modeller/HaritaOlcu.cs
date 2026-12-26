namespace Vy.Sunucu.Modeller;

/// <summary>
/// Enlem ve boylamı harita düzlemindeki metreye çevirir. Başlangıç, hizmet alanının kuzeybatı köşesidir;
/// x doğuya, y güneye artar (SVG ile aynı yön).
/// </summary>
public static class HaritaOlcu
{
    public const double Guney = 39.84, Kuzey = 39.97, Bati = 41.08, Dogu = 41.40;
    private const double MetreY = 110950;
    private static readonly double MetreX = 111320 * Math.Cos((Guney + Kuzey) / 2 * Math.PI / 180);

    public static double X(double boylam) => (boylam - Bati) * MetreX;
    public static double Y(double enlem) => (Kuzey - enlem) * MetreY;
    public static double Boylam(double x) => x / MetreX + Bati;
    public static double Enlem(double y) => Kuzey - y / MetreY;

    public static bool AlanIcinde(double enlem, double boylam) =>
        enlem is >= Guney and <= Kuzey && boylam is >= Bati and <= Dogu;
}
