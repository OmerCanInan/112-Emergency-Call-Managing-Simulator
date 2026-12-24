// Ana kayıt tablosu: doğrudan adresleme. Kaydın numarası dizideki yeridir; bulma tam 1 adım.
//
// Kararlar (21 Ara):
//   - Numaraları biz veriyoruz ve sırayla veriyoruz (1, 2, 3 …): numara = indis, hash gerekmez.
//   - Dizi dolunca 2 katına çıkar; eski hücreler tek tek kopyalanır. Ekleme ortalama O(1), büyütmede O(n).
//   - Kayıt silinmez (kapanan çağrı da saklanır); bu yüzden dizide boşluk oluşmaz.
//   - 0. hücre kullanılmaz: numara 1'den başlar, "kayitlar[no]" olduğu gibi kalır.
//
//   kayitlar:  [0: —] [1: kayıt] [2: kayıt] [3: kayıt] [4: boş] … [15: boş]     ← 16 hücre, 3 kayıt
//
//   adres(kayitlar[no]) = dizinin başlangıç adresi + no × hücre boyu   → dizi ne kadar büyük olursa olsun 1 adım
//
// Eşzamanlılık: sınıf kendisi kilit tutmaz; birden çok istekten erişilecekse çağıran kilitler.

namespace Vy.VeriYapilari;

public class KayitTablosu<T> where T : class
{
    T?[] kayitlar;

    public int Adet { get; private set; }
    public int HucreSayisi => kayitlar.Length;
    public int BuyutmeSayisi { get; private set; }

    public KayitTablosu(int baslangicHucre = 16)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(baslangicHucre, 2);
        kayitlar = new T?[baslangicHucre];
    }

    // NE İŞE YARAR: Kaydı sıradaki numaraya koyar, numarayı döndürür.  Ortalama O(1), büyütmede O(n).
    public int Ekle(T kayit)
    {
        int no = Adet + 1;
        if (no == kayitlar.Length)
        {
            kayitlar = Dizi.Buyut(kayitlar, kayitlar.Length * 2);   // hücre sayısı 2 katı, kayıtlar taşınır
            BuyutmeSayisi++;
        }
        kayitlar[no] = kayit;
        Adet = no;
        return no;
    }

    // NE İŞE YARAR: Numaradaki kaydı verir; böyle bir numara verilmediyse null.  O(1)
    public T? Bul(int no) => no >= 1 && no <= Adet ? kayitlar[no] : null;
}
