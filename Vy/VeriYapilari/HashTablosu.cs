// Hash tablosu: anahtar (metin) → değer, ortalama O(1). Sıfırdan; Dictionary vb. kullanılmaz.
//
// Kararlar (21 Ara):
//   - Çakışma: AYRIK ZİNCİRLEME. Her çekmece bir bağlı listenin başını tutar.
//   - Düğüm: sınıf (C'deki struct Dugum *sonraki işaretçisinin karşılığı: Dugum? Sonraki).
//   - Hash fonksiyonu: FNV-1a (32 bit). C#'ın GetHashCode()'u kullanılmaz: hazır bir fonksiyon,
//     üstelik .NET'te her açılışta farklı değer üretir; ölçümler tekrarlanamaz olur.
//   - Çekmece sayısı 2'nin kuvveti: çekmece = hash & (n - 1)  (bölme yok, tek bit işlemi).
//   - Doluluk (adet / çekmece) 0,75'i geçince çekmece sayısı 2 katına çıkar, her şey yeniden dağıtılır.
//
//   çekmece:  [0] → —
//             [1] → C000007 → —
//             [2] → C000123 → C000045 → —      ← çakışma: aynı çekmece, zincir
//
// Sayaçlar (Big-O ölçümü ve görüntüleyici için): Karsilastirma, BuyutmeSayisi.

namespace Vy.VeriYapilari;

public class HashTablosu<TDeger>
{
    public const double EnFazlaDoluluk = 0.75;

    class Dugum(string anahtar, TDeger deger, Dugum? sonraki)
    {
        public string Anahtar = anahtar;
        public TDeger Deger = deger;
        public Dugum? Sonraki = sonraki;
    }

    Dugum?[] cekmece;
    readonly bool buyusun;

    public int Adet { get; private set; }
    public int CekmeceSayisi => cekmece.Length;
    public long Karsilastirma { get; private set; }     // anahtar karşılaştırma sayısı (toplam)
    public int BuyutmeSayisi { get; private set; }

    // baslangic: 2'nin kuvvetine yukarı yuvarlanır.  buyusun=false: çekmece sayısı sabit kalır (çakışma testleri için).
    public HashTablosu(int baslangic = 16, bool buyusun = true)
    {
        int n = 1;
        while (n < baslangic) n <<= 1;
        cekmece = new Dugum?[n];
        this.buyusun = buyusun;
    }

    // NE İŞE YARAR: FNV-1a. Her karakter için: XOR, sonra asal sayıyla çarp.
    //   Karakterlerin her biri sonucun bütün bitlerini etkiler; "C000123" ile "C000124" çok farklı çıkar.
    public static uint Fnv1a(string s)
    {
        uint h = 2166136261;                 // FNV başlangıç değeri
        foreach (char c in s)
        {
            h ^= c;
            h *= 16777619;                   // FNV asal sayısı (taşma bilerek: mod 2^32)
        }
        return h;
    }

    int Yer(string anahtar, int n) => (int)(Fnv1a(anahtar) & (uint)(n - 1));

    // NE İŞE YARAR: Ekler; anahtar varsa değerini günceller.  Ortalama O(1), büyütmede O(n).
    public void Ekle(string anahtar, TDeger deger)
    {
        int i = Yer(anahtar, cekmece.Length);
        for (var d = cekmece[i]; d != null; d = d.Sonraki)
        {
            Karsilastirma++;
            if (d.Anahtar == anahtar) { d.Deger = deger; return; }
        }
        cekmece[i] = new Dugum(anahtar, deger, cekmece[i]);     // zincirin başına ekle: O(1)
        Adet++;
        if (buyusun && Adet > EnFazlaDoluluk * cekmece.Length)
            Buyut();
    }

    // NE İŞE YARAR: Anahtarı arar.  Ortalama O(1).
    public bool Bul(string anahtar, out TDeger deger)
    {
        for (var d = cekmece[Yer(anahtar, cekmece.Length)]; d != null; d = d.Sonraki)
        {
            Karsilastirma++;
            if (d.Anahtar == anahtar) { deger = d.Deger; return true; }
        }
        deger = default!;
        return false;
    }

    // NE İŞE YARAR: Siler (zincirden çıkarır).  Ortalama O(1).
    public bool Sil(string anahtar)
    {
        int i = Yer(anahtar, cekmece.Length);
        Dugum? onceki = null;
        for (var d = cekmece[i]; d != null; onceki = d, d = d.Sonraki)
        {
            Karsilastirma++;
            if (d.Anahtar != anahtar) continue;
            if (onceki == null) cekmece[i] = d.Sonraki;
            else onceki.Sonraki = d.Sonraki;
            Adet--;
            return true;
        }
        return false;
    }

    // NE İŞE YARAR: Çekmece sayısını 2 katına çıkarır, her düğümü yeni yerine taşır.  O(n)
    //   Düğümler yeniden oluşturulmaz, yalnızca bağları değişir.
    void Buyut()
    {
        var eski = cekmece;
        cekmece = new Dugum?[eski.Length * 2];
        foreach (var bas in eski)
        {
            var d = bas;
            while (d != null)
            {
                var sonraki = d.Sonraki;
                int i = Yer(d.Anahtar, cekmece.Length);
                d.Sonraki = cekmece[i];
                cekmece[i] = d;
                d = sonraki;
            }
        }
        BuyutmeSayisi++;
    }

    // NE İŞE YARAR: En uzun zincir (ölçüm ve görüntüleyici).  O(n)
    public int EnUzunZincir()
    {
        int enUzun = 0;
        foreach (var bas in cekmece)
        {
            int u = 0;
            for (var d = bas; d != null; d = d.Sonraki) u++;
            if (u > enUzun) enUzun = u;
        }
        return enUzun;
    }

    public void SayaclariSifirla() => Karsilastirma = 0;
}
