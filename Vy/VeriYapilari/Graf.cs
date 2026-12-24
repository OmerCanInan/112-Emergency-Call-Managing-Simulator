// Yol ağı: yönlü, ağırlıklı graf (düğüm = kavşak, kenar = yol parçası, ağırlık = geçiş süresi sn).
//
// Komşuluk listesi, C tarzı dizilerle (her düğümün kenarları dizilerin içinde bir bağlı liste):
//
//   ilkKenar[u]       → u'dan çıkan ilk kenarın numarası (yoksa -1)
//   hedef[e], sure[e] → e kenarının gittiği düğüm ve süresi
//   sonraki[e]        → u'nun bir sonraki kenarı (yoksa -1)
//
//   u = 0:  ilkKenar[0] = 4 → e4 (→ 2, 30 sn) → e1 (→ 1, 45 sn) → -1
//
// Bellek O(V + E). Komşuluk matrisi (V × V) yol ağında çok boş kalırdı: 10.000 kavşakta 100 milyon hücre.
//
// En kısa yol: Dijkstra ya da A*; ikisi de en küçük üstte IndeksliHeap kullanır.
//   A*: tahmin = düz çizgi uzaklığı / ağdaki en yüksek hız. Bu tahmin gerçek süreyi hiç aşmaz,
//   bu yüzden A* da en kısa yolu bulur; yalnızca hedefe doğru aradığı için daha az düğüm gezer.

namespace Vy.VeriYapilari;

public record YolSonucu(double SureSn, int[] Yol, int GezilenDugum)
{
    public bool Ulasilabilir => !double.IsPositiveInfinity(SureSn);
}

public class Graf
{
    const int Yok = -1;

    double[] x = new double[16], y = new double[16];           // düğüm koordinatı (metre)
    int[] ilkKenar = Dizi.Buyut(new int[0], 16, Yok);
    int[] hedef = new int[16], sonraki = new int[16];
    double[] sure = new double[16];
    double enYuksekHiz;                                         // m/sn, A* tahmini için

    public int DugumSayisi { get; private set; }
    public int KenarSayisi { get; private set; }

    // NE İŞE YARAR: Kavşak ekler, numarasını döndürür.  Ortalama O(1)
    public int DugumEkle(double xm, double ym)
    {
        if (DugumSayisi == x.Length)
        {
            x = Dizi.Buyut(x, DugumSayisi + 1);
            y = Dizi.Buyut(y, DugumSayisi + 1);
            ilkKenar = Dizi.Buyut(ilkKenar, DugumSayisi + 1, Yok);
        }
        x[DugumSayisi] = xm;
        y[DugumSayisi] = ym;
        return DugumSayisi++;
    }

    // NE İŞE YARAR: u → v tek yönlü yol ekler (u'nun listesinin başına).  Ortalama O(1)
    public void KenarEkle(int u, int v, double sureSn)
    {
        DugumDenetle(u);
        DugumDenetle(v);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sureSn);
        if (KenarSayisi == hedef.Length)
        {
            hedef = Dizi.Buyut(hedef, KenarSayisi + 1);
            sonraki = Dizi.Buyut(sonraki, KenarSayisi + 1);
            sure = Dizi.Buyut(sure, KenarSayisi + 1);
        }
        int e = KenarSayisi++;
        hedef[e] = v;
        sure[e] = sureSn;
        sonraki[e] = ilkKenar[u];
        ilkKenar[u] = e;
        enYuksekHiz = Math.Max(enYuksekHiz, Uzaklik(u, v) / sureSn);
    }

    // NE İŞE YARAR: İki yönlü yol (iki tek yönlü kenar).
    public void CiftYonluEkle(int u, int v, double sureSn)
    {
        KenarEkle(u, v, sureSn);
        KenarEkle(v, u, sureSn);
    }

    // NE İŞE YARAR: kaynak → hedef en kısa süreli yol.  aYildiz=false: Dijkstra.  O((V + E) log V)
    public YolSonucu EnKisaYol(int kaynak, int hedefDugum, bool aYildiz)
    {
        DugumDenetle(kaynak);
        DugumDenetle(hedefDugum);
        int n = DugumSayisi;
        var enKisa = new double[n];
        var onceki = new int[n];
        var bitti = new bool[n];
        for (int i = 0; i < n; i++) { enKisa[i] = double.PositiveInfinity; onceki[i] = Yok; }

        var sira = new IndeksliHeap(enBuyukUstte: false);
        enKisa[kaynak] = 0;
        sira.Ekle(kaynak, Tahmin(kaynak, hedefDugum, aYildiz));
        int gezilen = 0;

        while (sira.Adet > 0)
        {
            int u = sira.UstuCikar();
            bitti[u] = true;
            gezilen++;
            if (u == hedefDugum) break;

            for (int e = ilkKenar[u]; e != Yok; e = sonraki[e])
            {
                int v = hedef[e];
                double yeni = enKisa[u] + sure[e];
                if (bitti[v] || yeni >= enKisa[v]) continue;
                enKisa[v] = yeni;
                onceki[v] = u;
                double oncelik = yeni + Tahmin(v, hedefDugum, aYildiz);
                if (sira.Iceriyor(v)) sira.Degistir(v, oncelik);
                else sira.Ekle(v, oncelik);
            }
        }
        return new YolSonucu(enKisa[hedefDugum], YoluCikar(onceki, kaynak, hedefDugum, enKisa), gezilen);
    }

    double Tahmin(int u, int v, bool aYildiz) =>
        aYildiz && enYuksekHiz > 0 ? Uzaklik(u, v) / enYuksekHiz : 0;

    double Uzaklik(int u, int v)
    {
        double dx = x[u] - x[v], dy = y[u] - y[v];
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // onceki[] zincirini hedeften kaynağa geri yürür, ters çevirir.
    static int[] YoluCikar(int[] onceki, int kaynak, int hedefDugum, double[] enKisa)
    {
        if (double.IsPositiveInfinity(enKisa[hedefDugum])) return [];
        int uzunluk = 1;
        for (int d = hedefDugum; d != kaynak; d = onceki[d]) uzunluk++;
        var yol = new int[uzunluk];
        int i = uzunluk - 1;
        for (int d = hedefDugum; ; d = onceki[d])
        {
            yol[i--] = d;
            if (d == kaynak) break;
        }
        return yol;
    }

    void DugumDenetle(int u)
    {
        if (u < 0 || u >= DugumSayisi)
            throw new ArgumentOutOfRangeException(nameof(u), $"{u} numaralı düğüm yok");
    }
}
