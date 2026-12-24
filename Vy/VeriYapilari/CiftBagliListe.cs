// Çift bağlı liste: her düğüm hem öncekini hem sonrakini gösterir.
//
//   Bas → [A] ⇄ [B] ⇄ [C] ← Son
//
// Neden çift bağlı: elimizde düğüm varsa onu listeden çıkarmak O(1) (öncekini aramaya gerek yok).
// LRU önbelleği bunu kullanır: kullanılan kayıt başa taşınır, en eski (sondaki) atılır.
//
// Düğüm dışarıya verilir (Ekle onu döndürür) ama bağları yalnızca liste değiştirebilir.

namespace Vy.VeriYapilari;

public class CiftBagliListe<T>
{
    public class Dugum
    {
        public T Deger { get; }
        public Dugum? Onceki { get; internal set; }
        public Dugum? Sonraki { get; internal set; }
        internal CiftBagliListe<T>? Sahip;               // düğüm hangi listede (başka listenin düğümü karışmasın)

        internal Dugum(T deger) => Deger = deger;
    }

    public Dugum? Bas { get; private set; }
    public Dugum? Son { get; private set; }
    public int Adet { get; private set; }

    // NE İŞE YARAR: Başa yeni düğüm ekler, düğümü döndürür.  O(1)
    public Dugum BasaEkle(T deger)
    {
        var d = new Dugum(deger);
        BasaBagla(d);
        return d;
    }

    // NE İŞE YARAR: Düğümü listeden çıkarır.  O(1)
    public void Cikar(Dugum d)
    {
        if (d.Sahip != this)
            throw new InvalidOperationException("Düğüm bu listede değil");
        if (d.Onceki is null) Bas = d.Sonraki; else d.Onceki.Sonraki = d.Sonraki;
        if (d.Sonraki is null) Son = d.Onceki; else d.Sonraki.Onceki = d.Onceki;
        d.Onceki = d.Sonraki = null;
        d.Sahip = null;
        Adet--;
    }

    // NE İŞE YARAR: Var olan düğümü başa taşır (yeni düğüm oluşturmadan).  O(1)
    public void BasaTasi(Dugum d)
    {
        if (d == Bas) return;
        Cikar(d);
        BasaBagla(d);
    }

    void BasaBagla(Dugum d)
    {
        d.Sahip = this;
        d.Onceki = null;
        d.Sonraki = Bas;
        if (Bas is null) Son = d; else Bas.Onceki = d;
        Bas = d;
        Adet++;
    }
}
