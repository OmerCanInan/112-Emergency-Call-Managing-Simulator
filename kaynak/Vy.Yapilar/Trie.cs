using System;

namespace Vy.Yapilar;

/// <summary>Metinde bulunan ifade: ifadenin numarası ve kaçıncı kelimede başladığı.</summary>
public readonly record struct Eslesme(int IfadeNo, int Kelime);

/// <summary>
/// NE İŞE YARAR: Metinde hangi riskli ifadelerin geçtiğini, ifade sayısından bağımsız adımda bulur.
/// KULLANAN: PuanlamaServisi.
/// NASIL: Ortak başlangıçlar aynı dalı paylaşır. Arama her kelimenin başından başlar ve kelimenin ortasında bitebilir;
/// "kaniyor" ifadesi "kaniyordu" içinde de bulunur, "alev" ifadesi "salev" içinde bulunmaz.
/// ADIM: Kelime başına en çok en uzun ifadenin harf sayısı.
/// Metin önceden sadeleştirilmiş olmalıdır: yalnızca a-z, 0-9 ve tek boşluk.
/// </summary>
public sealed class Trie
{
    private const int Harf = 37;
    private int[] _cocuk = new int[64 * Harf];      // düğüm x harf -> çocuk düğüm (0: yok)
    private int[] _ifade = new int[64];             // düğümde biten ifadenin numarası (0: yok)
    private int _dugum = 1;

    public int DugumSayisi => _dugum;
    public long Adim { get; private set; }

    private static int Sira(char h) => h switch { >= 'a' and <= 'z' => h - 'a', >= '0' and <= '9' => h - '0' + 26, ' ' => 36, _ => -1 };

    /// <summary>İfadeyi 1 ve üzeri bir numarayla ekler. Aynı ifade ikinci kez eklenirse ilk numarası döner.</summary>
    public int Ekle(string ifade, int no)
    {
        var d = 0;
        foreach (var h in ifade)
        {
            var s = Sira(h);
            if (s < 0) throw new ArgumentException($"İfade sadeleştirilmemiş: \"{ifade}\"");
            if (_cocuk[d * Harf + s] == 0)
            {
                if (_dugum == _ifade.Length) { Array.Resize(ref _cocuk, _cocuk.Length * 2); Array.Resize(ref _ifade, _dugum * 2); }
                _cocuk[d * Harf + s] = _dugum++;
            }
            d = _cocuk[d * Harf + s];
        }
        if (d == 0) throw new ArgumentException("İfade boş.");
        return _ifade[d] == 0 ? _ifade[d] = no : _ifade[d];
    }

    /// <summary>Bulunanları verilen diziye yazar, kaç tane bulduğunu döndürür. Dizi dolarsa kalanlar yazılmaz.</summary>
    public int Ara(string metin, Span<Eslesme> bulunan)
    {
        int adet = 0, kelime = 0;
        for (var bas = 0; bas < metin.Length; bas++)
        {
            if (bas > 0 && metin[bas - 1] != ' ') continue;
            for (int i = bas, d = 0; i < metin.Length; i++)
            {
                Adim++;
                var s = Sira(metin[i]);
                if (s < 0 || (d = _cocuk[d * Harf + s]) == 0) break;
                if (_ifade[d] != 0 && adet < bulunan.Length) bulunan[adet++] = new(_ifade[d], kelime);
            }
            kelime++;
        }
        return adet;
    }
}
