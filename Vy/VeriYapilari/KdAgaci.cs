// KD-ağacı (2 boyutlu): noktaları sırayla x'e, y'ye, x'e … göre ikiye bölen ikili arama ağacı.
//
//            (40,60) x'e göre böler
//            /            \
//      (20,30) y'ye     (70,20) y'ye
//       /     \            \
//   (10,10)  (30,80)     (80,50)  x'e …
//
// Kullanım: "bu çağrının 300 m yakınında açık çağrı var mı?" (aynı olay → birleştirme).
// Koordinatlar metre cinsinden düz düzlemdedir (enlem/boylamı metreye çevirmek çağıranın işi).
//
// Yarıçap araması: bölen çizgiye uzaklık yarıçaptan büyükse o taraf hiç gezilmez (budama).
//   Dengeli ağaçta ortalama O(log n + bulunan); en kötü O(n).
//
// Silme: düğüm "silindi" diye işaretlenir, ağaçtan sökülmez (KD-ağacında gerçek silme ağacı
// yeniden kurmayı gerektirir). Aramalar işaretli düğümleri atlar. Silinenler çoğalınca Yeniden kur.

namespace Vy.VeriYapilari;

public class KdAgaci
{
    class Dugum(double x, double y, int anahtar)
    {
        public readonly double X = x, Y = y;
        public readonly int Anahtar = anahtar;
        public bool Silindi;
        public Dugum? Sol, Sag;

        public double Eksen(int derinlik) => derinlik % 2 == 0 ? X : Y;
    }

    Dugum? kok;

    public int Adet { get; private set; }            // silinmemiş nokta sayısı
    public int DugumSayisi { get; private set; }     // silinmiş işaretliler dahil
    public long Ziyaret { get; private set; }        // aramalarda gezilen düğüm sayısı (Big-O ölçümü)

    // NE İŞE YARAR: Noktayı ekler (eşitlikte sağa gider).  Ortalama O(log n)
    public void Ekle(double x, double y, int anahtar)
    {
        var yeni = new Dugum(x, y, anahtar);
        Adet++;
        DugumSayisi++;
        if (kok is null) { kok = yeni; return; }
        var d = kok;
        for (int derinlik = 0; ; derinlik++)
        {
            double deger = derinlik % 2 == 0 ? x : y;
            if (deger < d.Eksen(derinlik))
            {
                if (d.Sol is null) { d.Sol = yeni; return; }
                d = d.Sol;
            }
            else
            {
                if (d.Sag is null) { d.Sag = yeni; return; }
                d = d.Sag;
            }
        }
    }

    // NE İŞE YARAR: Noktayı silindi diye işaretler (ekleme yolunun aynısını izler).  Ortalama O(log n)
    public bool Sil(double x, double y, int anahtar)
    {
        var d = kok;
        for (int derinlik = 0; d is not null; derinlik++)
        {
            if (!d.Silindi && d.Anahtar == anahtar && d.X == x && d.Y == y)
            {
                d.Silindi = true;
                Adet--;
                return true;
            }
            d = (derinlik % 2 == 0 ? x : y) < d.Eksen(derinlik) ? d.Sol : d.Sag;
        }
        return false;
    }

    // NE İŞE YARAR: (x, y)'ye en fazla "yaricap" uzaklıktaki her nokta için bulundu(anahtar) çağrılır.
    public void YaricapIcinde(double x, double y, double yaricap, Action<int> bulundu) =>
        Ara(kok, 0, x, y, yaricap, bulundu);

    // NE İŞE YARAR: Silinmemiş noktalarla ağacı dengeli kurar (her seviyede ortanca kök olur).
    //   Her seviyede eklemeli sıralama: en kötü O(n²); açık çağrı sayısı küçük olduğu için yeterli.
    public void YenidenKur()
    {
        var noktalar = new Dugum[Adet];
        int n = 0;
        Topla(kok, noktalar, ref n);
        kok = Kur(noktalar, 0, n, 0);
        DugumSayisi = n;
    }

    // NE İŞE YARAR: Ağacın yüksekliği (görüntüleyici ve denge kontrolü).  O(n)
    public int Yukseklik() => Yukseklik(kok);

    void Ara(Dugum? d, int derinlik, double x, double y, double r, Action<int> bulundu)
    {
        if (d is null) return;
        Ziyaret++;
        double dx = d.X - x, dy = d.Y - y;
        if (!d.Silindi && dx * dx + dy * dy <= r * r) bulundu(d.Anahtar);

        double fark = (derinlik % 2 == 0 ? x : y) - d.Eksen(derinlik);   // bölen çizgiye işaretli uzaklık
        var yakin = fark < 0 ? d.Sol : d.Sag;
        var uzak = fark < 0 ? d.Sag : d.Sol;
        Ara(yakin, derinlik + 1, x, y, r, bulundu);
        if (Math.Abs(fark) <= r)                                          // çizginin öbür yanına ulaşabilir mi?
            Ara(uzak, derinlik + 1, x, y, r, bulundu);
    }

    static void Topla(Dugum? d, Dugum[] hedef, ref int n)
    {
        if (d is null) return;
        if (!d.Silindi) hedef[n++] = d;
        Topla(d.Sol, hedef, ref n);
        Topla(d.Sag, hedef, ref n);
    }

    // noktalar[bas..son) aralığını eksene göre sıralar, ortancayı kök yapar.
    static Dugum? Kur(Dugum[] noktalar, int bas, int son, int derinlik)
    {
        if (bas >= son) return null;
        EklemeliSirala(noktalar, bas, son, derinlik);
        int orta = (bas + son) / 2;
        while (orta > bas && noktalar[orta - 1].Eksen(derinlik) == noktalar[orta].Eksen(derinlik))
            orta--;                                                       // eşitler sağda kalsın (ekleme kuralı)
        var o = noktalar[orta];
        var kok = new Dugum(o.X, o.Y, o.Anahtar)
        {
            Sol = Kur(noktalar, bas, orta, derinlik + 1),
            Sag = Kur(noktalar, orta + 1, son, derinlik + 1),
        };
        return kok;
    }

    static void EklemeliSirala(Dugum[] a, int bas, int son, int derinlik)
    {
        for (int i = bas + 1; i < son; i++)
        {
            var anahtar = a[i];
            int j = i;
            while (j > bas && a[j - 1].Eksen(derinlik) > anahtar.Eksen(derinlik))
            {
                a[j] = a[j - 1];
                j--;
            }
            a[j] = anahtar;
        }
    }

    static int Yukseklik(Dugum? d) => d is null ? 0 : 1 + Math.Max(Yukseklik(d.Sol), Yukseklik(d.Sag));
}
