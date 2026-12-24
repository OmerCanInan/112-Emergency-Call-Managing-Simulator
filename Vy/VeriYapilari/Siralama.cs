// Seçmeli sıralama, yalnızca ilk k tur: dizinin en iyi k elemanını başa getirir.
//
//   Tur 1: hepsinin içinden en iyisini bul → 0. yere koy
//   Tur 2: kalanların içinden en iyisini bul → 1. yere koy
//   Tur 3: …                                → 2. yere koy          (k = 3'te dur)
//
// Tam seçmeli sıralama O(n²); biz k turda duruyoruz: O(k·n). Kullanım: en uygun 3 birim (k = 3).
// k küçükken heap kurmaktan ya da bütün diziyi sıralamaktan daha basit ve yeterince hızlı.

namespace Vy.VeriYapilari;

public static class Siralama
{
    // NE İŞE YARAR: dizi[0..adet) içinden en iyi k elemanı sırayla başa taşır (yerinde).
    //   karsilastir(a, b) < 0 → a daha iyi.  Dönen: yapılan karşılaştırma sayısı.  O(k·n)
    public static long SecmeliIlkK<T>(T[] dizi, int adet, int k, Comparison<T> karsilastir)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(adet, dizi.Length);
        long karsilastirma = 0;
        int tur = Math.Min(k, adet);
        for (int i = 0; i < tur; i++)
        {
            int enIyi = i;
            for (int j = i + 1; j < adet; j++)
            {
                karsilastirma++;
                if (karsilastir(dizi[j], dizi[enIyi]) < 0) enIyi = j;
            }
            (dizi[i], dizi[enIyi]) = (dizi[enIyi], dizi[i]);
        }
        return karsilastirma;
    }
}
