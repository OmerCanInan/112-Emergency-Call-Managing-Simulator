// LRU önbelleği (en uzun süredir kullanılmayanı at): hash tablosu + çift bağlı liste.
//
//   hash:   anahtar → listedeki düğüm          (bulmak O(1))
//   liste:  en yeni [Bas] ⇄ … ⇄ [Son] en eski   (sırayı tutmak O(1))
//
//   Bul:  hash'te var mı? → varsa düğümü başa taşı (isabet), yoksa ıska.
//   Ekle: doluysa sondakini (en eski) hem listeden hem hash'ten at, yenisini başa ekle.
//
// Kullanım (sevk adımı): anahtar "birimDüğümü:olayDüğümü", değer yol süresi.
// Aynı yol tekrar sorulursa Dijkstra/A* yeniden çalışmaz.

namespace Vy.VeriYapilari;

public class LruOnbellek<TDeger>
{
    record Kayit(string Anahtar, TDeger Deger);

    readonly HashTablosu<CiftBagliListe<Kayit>.Dugum> yerler = new();
    readonly CiftBagliListe<Kayit> sira = new();

    public int Kapasite { get; }
    public int Adet => sira.Adet;
    public long Isabet { get; private set; }
    public long Iska { get; private set; }

    public LruOnbellek(int kapasite)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(kapasite, 1);
        Kapasite = kapasite;
    }

    // NE İŞE YARAR: Anahtarı arar; bulursa "en yeni" yapar.  O(1)
    public bool Bul(string anahtar, out TDeger deger)
    {
        if (yerler.Bul(anahtar, out var d))
        {
            sira.BasaTasi(d);
            Isabet++;
            deger = d.Deger.Deger;
            return true;
        }
        Iska++;
        deger = default!;
        return false;
    }

    // NE İŞE YARAR: Ekler ya da günceller; doluysa en eskiyi atar.  O(1)
    public void Ekle(string anahtar, TDeger deger)
    {
        if (yerler.Bul(anahtar, out var eski))
            sira.Cikar(eski);
        else if (sira.Adet == Kapasite)
            EnEskiyiAt();
        yerler.Ekle(anahtar, sira.BasaEkle(new Kayit(anahtar, deger)));
    }

    // NE İŞE YARAR: Görüntüleyici için anahtarları en yeniden en eskiye verir.  O(n)
    public string[] AnahtarlarYenidenEskiye()
    {
        var sonuc = new string[sira.Adet];
        int i = 0;
        for (var d = sira.Bas; d is not null; d = d.Sonraki) sonuc[i++] = d.Deger.Anahtar;
        return sonuc;
    }

    void EnEskiyiAt()
    {
        var en = sira.Son!;
        sira.Cikar(en);
        yerler.Sil(en.Deger.Anahtar);
    }
}
