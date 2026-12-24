// Sıralı liste: dizi her an sıralı durur; yeni anahtar EKLEMELİ SIRALAMA adımıyla yerine sokulur.
//
//   Ekle(C8, öncelik 75):   [C7 95] [C3 80] [C9 70] [C1 40]
//                                         ↑ buraya; C9 ve C1 birer sağa kayar
//                           [C7 95] [C3 80] [C8 75] [C9 70] [C1 40]
//
// Eklemeli sıralamanın bir turu budur: sondan başla, yerini bulana kadar büyükleri sağa kaydır.
// Liste zaten sıralı olduğu için her ekleme tek tur: O(n); tüm listeyi yeniden sıralamak gerekmez.
// Anahtarlar neredeyse sıralı geliyorsa (arşivde kapanış zamanı) kaydırma çoğu zaman 0: O(1).
//
// Kullanım: yönlendiricinin ekran listesi (önceliğe göre), arşiv (kapanış zamanına göre).
// Sıra, dışarıdan verilen karşılaştırmayla belirlenir; liste yalnızca anahtar (çağrı numarası) tutar.

namespace Vy.VeriYapilari;

public class SiraliListe(Comparison<int> karsilastir)
{
    int[] dizi = new int[16];

    public int Adet { get; private set; }
    public long Kaydirma { get; private set; }

    public int this[int i] =>
        i >= 0 && i < Adet ? dizi[i] : throw new ArgumentOutOfRangeException(nameof(i));

    // NE İŞE YARAR: Anahtarı sıradaki yerine sokar (eklemeli sıralama adımı).  O(n), neredeyse sıralıysa O(1)
    //   Eşit olanların arkasına girer: aynı öncelikte önce gelen önde kalır.
    public void Ekle(int anahtar)
    {
        if (Adet == dizi.Length)
            dizi = Dizi.Buyut(dizi, Adet + 1);
        int j = Adet;
        while (j > 0 && karsilastir(dizi[j - 1], anahtar) > 0)
        {
            dizi[j] = dizi[j - 1];
            j--;
            Kaydirma++;
        }
        dizi[j] = anahtar;
        Adet++;
    }

    // NE İŞE YARAR: Anahtarı bulur ve çıkarır; arkadakiler bir sola kayar.  O(n)
    public bool Cikar(int anahtar)
    {
        int i = IndisBul(anahtar);
        if (i < 0) return false;
        for (; i < Adet - 1; i++)
        {
            dizi[i] = dizi[i + 1];
            Kaydirma++;
        }
        Adet--;
        return true;
    }

    // NE İŞE YARAR: Önceliği değişen anahtarı yeni yerine taşır (çıkar + yeniden ekle).  O(n)
    public void YenidenYerlestir(int anahtar)
    {
        if (Cikar(anahtar)) Ekle(anahtar);
    }

    int IndisBul(int anahtar)
    {
        for (int i = 0; i < Adet; i++)
            if (dizi[i] == anahtar) return i;
        return -1;
    }
}
