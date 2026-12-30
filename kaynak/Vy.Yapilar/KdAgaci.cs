using System;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Bir konuma en yakın kavşağı bulur.
/// KULLANAN: RotaServisi (çağrının ve birimin kavşağı).
/// NASIL: Noktalar sırayla x'e ve y'ye göre ortadan ikiye bölünür. Ağaç ayrı düğüm saklamaz: her aralığın ortasındaki nokta o alt ağacın köküdür.
/// ADIM: Kurma ortalama n log n (her düzeyde ortanca, hızlı seçimle bulunur); arama dengeli ağaçta ortalama log n.
/// </summary>
public sealed class KdAgaci
{
    private readonly double[] _x, _y;
    private readonly int[] _nokta;

    /// <summary>Bakılan nokta sayısı (ölçüm için).</summary>
    public long Bakilan { get; private set; }

    /// <summary>Noktaların numarası dizideki yeridir.</summary>
    public KdAgaci(double[] x, double[] y)
    {
        (_x, _y, _nokta) = (x, y, new int[x.Length]);
        for (var i = 0; i < _nokta.Length; i++) _nokta[i] = i;
        Kur(0, _nokta.Length - 1, true);
    }

    private double Deger(int nokta, bool xEkseni) => xEkseni ? _x[nokta] : _y[nokta];

    private void Kur(int sol, int sag, bool xEkseni)
    {
        if (sol >= sag) return;
        var orta = (sol + sag) / 2;
        OrtayaGetir(sol, sag, orta, xEkseni);
        Kur(sol, orta - 1, !xEkseni);
        Kur(orta + 1, sag, !xEkseni);
    }

    // Hızlı seçim: aralığı pivotla böler, yalnızca ortancanın bulunduğu tarafla devam eder.
    private void OrtayaGetir(int sol, int sag, int hedef, bool xEkseni)
    {
        while (sol < sag)
        {
            var pivot = Deger(_nokta[(sol + sag) / 2], xEkseni);
            int i = sol, j = sag;
            while (i <= j)
            {
                while (Deger(_nokta[i], xEkseni) < pivot) i++;
                while (Deger(_nokta[j], xEkseni) > pivot) j--;
                if (i > j) break;
                (_nokta[i], _nokta[j]) = (_nokta[j], _nokta[i]);
                i++; j--;
            }
            if (hedef <= j) sag = j; else if (hedef >= i) sol = i; else return;
        }
    }

    /// <summary>En yakın noktanın numarası; hiç nokta yoksa -1.</summary>
    public int EnYakin(double x, double y)
    {
        var (en, uzaklik) = (-1, double.MaxValue);
        Ara(0, _nokta.Length - 1, true, x, y, ref en, ref uzaklik);
        return en;
    }

    private void Ara(int sol, int sag, bool xEkseni, double x, double y, ref int en, ref double uzaklik)
    {
        if (sol > sag) return;
        var orta = (sol + sag) / 2;
        var n = _nokta[orta];
        Bakilan++;
        var u = (_x[n] - x) * (_x[n] - x) + (_y[n] - y) * (_y[n] - y);
        if (u < uzaklik || (u == uzaklik && n < en)) (en, uzaklik) = (n, u);
        var fark = (xEkseni ? x : y) - Deger(n, xEkseni);
        if (fark <= 0) Ara(sol, orta - 1, !xEkseni, x, y, ref en, ref uzaklik); else Ara(orta + 1, sag, !xEkseni, x, y, ref en, ref uzaklik);
        if (fark * fark > uzaklik) return;                       // bölme çizgisinin ötesinde daha yakını olamaz
        if (fark <= 0) Ara(orta + 1, sag, !xEkseni, x, y, ref en, ref uzaklik); else Ara(sol, orta - 1, !xEkseni, x, y, ref en, ref uzaklik);
    }
}
