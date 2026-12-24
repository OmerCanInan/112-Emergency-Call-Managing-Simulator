// Trie (önek ağacı): ifadeleri harf harf saklar; metinde geçen ifadeleri tek geçişte bulur.
//
//   kök ─ k ─ a ─ l ─ p ─ ␣ ─ k ─ r ─ i ─ z ─ i ●          "kalp krizi"   (● = ifade bitti, değeri var)
//                 │   └ b ─ i ─ ␣ ─ d ─ u ─ r ─ d ─ u ●    "kalbi durdu"  ("ka" ve "kal" ortak)
//                 └ n ─ ı ─ y ─ o ─ r ●                    "kanıyor"
//
// Kurallar:
//   - Alfabe: Türkçe 29 harf + boşluk (30 çocuk). Her düğümde 30'luk dizi: çocuğa geçiş O(1).
//   - Büyük/küçük harf ayrılmaz; Türkçe kurala göre küçültülür (I → ı, İ → i). â, î, û → a, i, u.
//   - Harf olmayan her şey (noktalama, rakam, birden çok boşluk) tek boşluk sayılır.
//   - Eşleşme kelime BAŞINDA başlar ama kelimenin ortasında bitebilir: Türkçe ekler için
//     ("kanıyor" ifadesi "kanıyordu" kelimesinde de bulunur). "kan" ifadesi "okan"da bulunmaz.
//
// Maliyet: Ekle O(ifade uzunluğu). Tara O(metin uzunluğu × en uzun ifade); ifade sayısından bağımsız.

namespace Vy.VeriYapilari;

public class Trie<TDeger>
{
    const string Alfabe = "abcçdefgğhıijklmnoöprsştuüvyz ";
    const char Bosluk = ' ';

    class Dugum
    {
        public readonly Dugum?[] Cocuklar = new Dugum?[Alfabe.Length];
        public bool IfadeSonu;
        public TDeger Deger = default!;
    }

    readonly Dugum kok = new();

    public int IfadeSayisi { get; private set; }
    public int DugumSayisi { get; private set; } = 1;

    // NE İŞE YARAR: İfadeyi ekler; varsa değerini günceller.  O(ifade uzunluğu)
    public void Ekle(string ifade, TDeger deger)
    {
        string temiz = Normallestir(ifade);
        if (temiz.Length == 0)
            throw new ArgumentException("İfadede harf yok", nameof(ifade));
        var d = kok;
        foreach (char c in temiz)
        {
            int i = Alfabe.IndexOf(c);
            if (d.Cocuklar[i] is null) { d.Cocuklar[i] = new Dugum(); DugumSayisi++; }
            d = d.Cocuklar[i]!;
        }
        if (!d.IfadeSonu) IfadeSayisi++;
        d.IfadeSonu = true;
        d.Deger = deger;
    }

    // NE İŞE YARAR: İfade tam olarak var mı?  O(ifade uzunluğu)
    public bool Bul(string ifade, out TDeger deger)
    {
        var d = kok;
        foreach (char c in Normallestir(ifade))
        {
            d = d.Cocuklar[Alfabe.IndexOf(c)];
            if (d is null) break;
        }
        deger = d is { IfadeSonu: true } ? d.Deger : default!;
        return d is { IfadeSonu: true };
    }

    // NE İŞE YARAR: Metinde geçen bütün ifadeleri bulur; her biri için "bulundu(ifadenin değeri)" çağrılır.
    //   Aynı ifade metinde iki kez geçerse iki kez bildirilir.
    public void Tara(string metin, Action<TDeger> bulundu)
    {
        string m = Normallestir(metin);
        for (int bas = 0; bas < m.Length; bas++)
        {
            if (bas > 0 && m[bas - 1] != Bosluk) continue;           // yalnızca kelime başlarından
            var d = kok;
            for (int i = bas; i < m.Length; i++)
            {
                d = d.Cocuklar[Alfabe.IndexOf(m[i])];
                if (d is null) break;
                if (d.IfadeSonu) bulundu(d.Deger);
            }
        }
    }

    // NE İŞE YARAR: Metni alfabeye indirger: küçük harf, harf dışı → tek boşluk, baş/son boşluk yok.
    public static string Normallestir(string metin)
    {
        var sonuc = new char[metin.Length];
        int n = 0;
        foreach (char ham in metin)
        {
            char c = KucukHarf(ham);
            if (Alfabe.IndexOf(c) >= 0 && c != Bosluk)
                sonuc[n++] = c;
            else if (n > 0 && sonuc[n - 1] != Bosluk)
                sonuc[n++] = Bosluk;
        }
        if (n > 0 && sonuc[n - 1] == Bosluk) n--;
        return new string(sonuc, 0, n);
    }

    static char KucukHarf(char c) => c switch
    {
        'I' => 'ı',
        'İ' => 'i',
        'â' or 'Â' => 'a',
        'î' or 'Î' => 'i',
        'û' or 'Û' => 'u',
        _ => char.ToLowerInvariant(c),
    };
}
