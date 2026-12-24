// İndeksli heap (öncelik kuyruğu): anahtarlar (çağrı numarası ya da yol düğümü) önceliğe göre dizilir.
//
//   Dizi üzerinde tam ikili ağaç:  i'nin ebeveyni (i-1)/2, çocukları 2i+1 ve 2i+2.
//
//            [0] C7 (95)                 heap  = [C7, C3, C9, C1, C4]
//           /          \                 yer[7] = 0, yer[3] = 1, yer[9] = 2 …   ← "indeksli" olan bu
//      [1] C3 (80)   [2] C9 (70)
//      /       \
//  [3] C1 (40) [4] C4 (60)
//
// İki yönlü kullanılır:
//   - En büyük üstte: en acil çağrı (öncelik kuyruğu). Birleşen çağrıda öncelik artar → Degistir.
//   - En küçük üstte: Dijkstra/A* (en kısa süreli düğüm). Daha kısa yol bulunursa süre azalır → Degistir.
//
// "yer" dizisi sayesinde bir anahtarın heap'teki yeri O(1) bulunur; öncelik değiştirmek O(log n) olur.
// (yer olmasaydı önce anahtarı heap'te aramak gerekirdi: O(n).)
//
// Eşit öncelikte küçük anahtar üstte: önce gelen çağrı önce (sonuç her çalıştırmada aynı).
//
//   Ekle, UstuCikar, Degistir, Cikar: O(log n)     Ust, Iceriyor: O(1)

namespace Vy.VeriYapilari;

public class IndeksliHeap
{
    const int Yok = -1;

    readonly bool enBuyukUstte;
    int[] heap = new int[16];          // heap[i] = anahtar
    int[] yer = Dizi.Buyut(new int[0], 16, Yok); // yer[anahtar] = heap'teki indisi, yoksa Yok
    double[] oncelik = new double[16];   // oncelik[anahtar]

    public int Adet { get; private set; }
    public long Karsilastirma { get; private set; }

    public IndeksliHeap(bool enBuyukUstte) => this.enBuyukUstte = enBuyukUstte;

    public bool Iceriyor(int anahtar) => anahtar >= 0 && anahtar < yer.Length && yer[anahtar] != Yok;

    public double Oncelik(int anahtar) =>
        Iceriyor(anahtar) ? oncelik[anahtar] : throw new KeyNotFoundException($"{anahtar} heap'te yok");

    // NE İŞE YARAR: En üstteki anahtar (çıkarmadan).  O(1)
    public int Ust => Adet > 0 ? heap[0] : throw new InvalidOperationException("Heap boş");

    // NE İŞE YARAR: Anahtarı ekler, yukarı doğru yerine taşır.  O(log n)
    public void Ekle(int anahtar, double deger)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(anahtar);
        if (Iceriyor(anahtar))
            throw new InvalidOperationException($"{anahtar} zaten heap'te; önceliği değiştirmek için Degistir");
        if (anahtar >= yer.Length)
        {
            yer = Dizi.Buyut(yer, anahtar + 1, Yok);
            oncelik = Dizi.Buyut(oncelik, anahtar + 1);
        }
        if (Adet == heap.Length)
            heap = Dizi.Buyut(heap, Adet + 1);

        oncelik[anahtar] = deger;
        heap[Adet] = anahtar;
        yer[anahtar] = Adet;
        Adet++;
        Yukari(Adet - 1);
    }

    // NE İŞE YARAR: En üsttekini çıkarır ve döndürür.  O(log n)
    public int UstuCikar()
    {
        int ust = Ust;
        Cikar(ust);
        return ust;
    }

    // NE İŞE YARAR: Anahtarın önceliğini değiştirir; artarsa/azalırsa uygun yöne taşır.  O(log n)
    public void Degistir(int anahtar, double yeni)
    {
        double eski = Oncelik(anahtar);
        oncelik[anahtar] = yeni;
        int i = yer[anahtar];
        if (yeni == eski) return;
        if (Ustte(yeni, eski)) Yukari(i); else Asagi(i);
    }

    // NE İŞE YARAR: Anahtarı heap'in ortasından çıkarır (ör. çağrı kapandı ya da birleşti).  O(log n)
    public void Cikar(int anahtar)
    {
        if (!Iceriyor(anahtar))
            throw new KeyNotFoundException($"{anahtar} heap'te yok");
        int i = yer[anahtar];
        Adet--;
        Takas(i, Adet);                    // sondakini boşalan yere koy
        yer[anahtar] = Yok;
        if (i < Adet)
        {
            Yukari(i);
            Asagi(i);
        }
    }

    // NE İŞE YARAR: Görüntüleyici için heap dizisinin kopyası (anahtarlar, ağaç sırasıyla).  O(n)
    public int[] DiziKopyasi()
    {
        var kopya = new int[Adet];
        for (int i = 0; i < Adet; i++) kopya[i] = heap[i];
        return kopya;
    }

    // a önceliği, b önceliğinin üstünde mi durmalı?
    bool Ustte(double a, double b) => enBuyukUstte ? a > b : a < b;

    // heap[i], heap[j]'nin üstünde mi durmalı? (eşitlikte küçük anahtar üstte)
    bool UsttedirIndis(int i, int j)
    {
        Karsilastirma++;
        int a = heap[i], b = heap[j];
        if (oncelik[a] != oncelik[b]) return Ustte(oncelik[a], oncelik[b]);
        return a < b;
    }

    void Yukari(int i)
    {
        while (i > 0)
        {
            int ebeveyn = (i - 1) / 2;
            if (!UsttedirIndis(i, ebeveyn)) return;
            Takas(i, ebeveyn);
            i = ebeveyn;
        }
    }

    void Asagi(int i)
    {
        while (true)
        {
            int sol = 2 * i + 1, sag = sol + 1, en = i;
            if (sol < Adet && UsttedirIndis(sol, en)) en = sol;
            if (sag < Adet && UsttedirIndis(sag, en)) en = sag;
            if (en == i) return;
            Takas(i, en);
            i = en;
        }
    }

    void Takas(int i, int j)
    {
        (heap[i], heap[j]) = (heap[j], heap[i]);
        yer[heap[i]] = i;
        yer[heap[j]] = j;
    }
}
