using System;

namespace Vy.Yapilar;

/// <summary>İki kavşak arasındaki yol. TekYon doğruysa yalnızca Bas'tan Son'a gidilir.</summary>
public readonly record struct Yol(int Bas, int Son, float Saniye, bool TekYon);

/// <summary>
/// NE İŞE YARAR: Kavşakları ve yolları tutar, en kısa süreli yolu bulur.
/// KULLANAN: RotaServisi.
/// NASIL: Komşuluk listesi, üç düz dizide durur: kavşağın komşuları _komsu dizisinde yan yanadır, _bas nereden başladığını söyler.
/// Aynı yollar bir de ters yönlü saklanır; olaydan geriye arama tek yönlü sokaklarda da doğru süreyi verir.
/// ADIM: Arama en çok (kavşak + yol) x log kavşak.
/// </summary>
public sealed class YolAgi
{
    private sealed class Yon
    {
        public required int[] Bas, Komsu;
        public required float[] Saniye;
    }

    private readonly Yon _ileri, _geri;
    private readonly double[] _x, _y;
    private readonly double _enHizli;               // metre / saniye; A* tahmininin süreyi aşmamasını sağlar

    public int KavsakSayisi => _x.Length;

    /// <summary>Son aramada süresi kesinleşen kavşak sayısı (ölçüm için).</summary>
    public int SonGezilen { get; private set; }

    public YolAgi(double[] x, double[] y, Yol[] yollar)
    {
        (_x, _y) = (x, y);
        (_ileri, _geri) = (Kur(yollar, false), Kur(yollar, true));
        foreach (var k in yollar)
            if (k.Saniye > 0) _enHizli = Math.Max(_enHizli, Uzaklik(k.Bas, k.Son) / k.Saniye);
    }

    private double Uzaklik(int a, int b) => Math.Sqrt((_x[a] - _x[b]) * (_x[a] - _x[b]) + (_y[a] - _y[b]) * (_y[a] - _y[b]));

    private Yon Kur(Yol[] yollar, bool ters)
    {
        var bas = new int[_x.Length + 1];
        foreach (var k in yollar)                                       // 1. geçiş: her kavşağın kaç komşusu var
        {
            if (!k.TekYon || !ters) bas[k.Bas + 1]++;
            if (!k.TekYon || ters) bas[k.Son + 1]++;
        }
        for (var i = 0; i < _x.Length; i++) bas[i + 1] += bas[i];
        var (komsu, sn, uc) = (new int[bas[^1]], new float[bas[^1]], (int[])bas.Clone());
        foreach (var k in yollar)                                       // 2. geçiş: komşular yerlerine yazılır
        {
            if (!k.TekYon || !ters) { komsu[uc[k.Bas]] = k.Son; sn[uc[k.Bas]++] = k.Saniye; }
            if (!k.TekYon || ters) { komsu[uc[k.Son]] = k.Bas; sn[uc[k.Son]++] = k.Saniye; }
        }
        return new Yon { Bas = bas, Komsu = komsu, Saniye = sn };
    }

    /// <summary>
    /// Olaydan geriye doğru tek Dijkstra: verilen başlangıçların her birinden olaya kaç saniyede gelinir?
    /// Hepsinin süresi kesinleşince durur. Ulaşılamayan başlangıcın süresi sonsuzdur.
    /// </summary>
    public double[] OlayaSureler(int olay, int[] baslangiclar)
    {
        var sure = SonsuzDizi();
        var bitti = new bool[_x.Length];
        var heap = new IndeksliHeap(_x.Length);
        var aranan = new bool[_x.Length];
        var kalan = 0;
        foreach (var b in baslangiclar) if (!aranan[b]) { aranan[b] = true; kalan++; }

        sure[olay] = 0;
        heap.Ekle(olay, 0);
        SonGezilen = 0;
        while (heap.Sayi > 0 && kalan > 0)
        {
            var k = heap.UsttekiniAl();
            bitti[k] = true;
            SonGezilen++;
            if (aranan[k]) kalan--;
            for (var i = _geri.Bas[k]; i < _geri.Bas[k + 1]; i++)
            {
                var (n, yeni) = (_geri.Komsu[i], sure[k] + _geri.Saniye[i]);
                if (bitti[n] || yeni >= sure[n]) continue;
                sure[n] = yeni;
                if (heap.Icerir(n)) heap.Degistir(n, yeni); else heap.Ekle(n, yeni);
            }
        }
        var sonuc = new double[baslangiclar.Length];
        for (var i = 0; i < sonuc.Length; i++) sonuc[i] = bitti[baslangiclar[i]] ? sure[baslangiclar[i]] : double.PositiveInfinity;
        return sonuc;
    }

    /// <summary>
    /// A*: tek birimden olaya giden yolun kavşakları ve süresi. Heap'te "şimdiye kadarki süre + hedefe kuş uçuşu en az süre" tutulur;
    /// arama hedefe yöneldiği için Dijkstra'dan az kavşak gezer, bulduğu süre aynıdır. Yol yoksa kavşak dizisi boştur.
    /// </summary>
    public (double Saniye, int[] Kavsaklar) Rota(int bas, int hedef)
    {
        var sure = SonsuzDizi();
        var onceki = new int[_x.Length];
        var bitti = new bool[_x.Length];
        var heap = new IndeksliHeap(_x.Length);
        sure[bas] = 0;
        onceki[bas] = -1;
        heap.Ekle(bas, EnAz(bas, hedef));
        SonGezilen = 0;
        while (heap.Sayi > 0)
        {
            var k = heap.UsttekiniAl();
            bitti[k] = true;
            SonGezilen++;
            if (k == hedef) return (sure[k], YoluTopla(onceki, hedef));
            for (var i = _ileri.Bas[k]; i < _ileri.Bas[k + 1]; i++)
            {
                var (n, yeni) = (_ileri.Komsu[i], sure[k] + _ileri.Saniye[i]);
                if (bitti[n] || yeni >= sure[n]) continue;
                (sure[n], onceki[n]) = (yeni, k);
                var tahmin = yeni + EnAz(n, hedef);
                if (heap.Icerir(n)) heap.Degistir(n, tahmin); else heap.Ekle(n, tahmin);
            }
        }
        return (double.PositiveInfinity, []);
    }

    private double EnAz(int a, int b) => _enHizli > 0 ? Uzaklik(a, b) / _enHizli * 0.999999 : 0;   // yuvarlama tahmini büyütmesin

    private double[] SonsuzDizi()
    {
        var d = new double[_x.Length];
        for (var i = 0; i < d.Length; i++) d[i] = double.PositiveInfinity;
        return d;
    }

    private static int[] YoluTopla(int[] onceki, int hedef)
    {
        var adet = 0;
        for (var k = hedef; k != -1; k = onceki[k]) adet++;
        var yol = new int[adet];
        for (var k = hedef; k != -1; k = onceki[k]) yol[--adet] = k;
        return yol;
    }
}
