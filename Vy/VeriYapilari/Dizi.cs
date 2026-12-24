// Dinamik dizilerin ortak büyütme işlemi (kayıt tablosu, heap, sıralı liste, graf kullanır).
//
// C'deki realloc'un elle yazılmış hâli: yeni, daha büyük bir blok aç; eski elemanları tek tek taşı.
// Array.Resize gibi hazır fonksiyonlar kullanılmaz.

namespace Vy.VeriYapilari;

static class Dizi
{
    // NE İŞE YARAR: Diziyi en az "gereken" boya, 2'şer katlayarak büyütür; yeni alanlar "bos" ile dolar.  O(n)
    public static T[] Buyut<T>(T[] eski, int gereken, T bos = default!)
    {
        int boy = Math.Max(eski.Length, 1);
        while (boy < gereken) boy *= 2;
        var yeni = new T[boy];
        for (int i = 0; i < eski.Length; i++) yeni[i] = eski[i];
        for (int i = eski.Length; i < boy; i++) yeni[i] = bos;
        return yeni;
    }
}
