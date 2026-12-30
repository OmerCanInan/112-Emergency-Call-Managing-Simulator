using System.Text;
using Vy.Sunucu.Motor;
using Vy.Yapilar;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Metnin kelime puanını bulur: riskli ifadelerin ve birlikte arama kurallarının en yüksek ağırlığı, hiçbiri yoksa 0.
/// KULLANDIĞI YAPI: Trie. İfadeler ve kuralların kelimeleri aynı ağaçta durur.
/// </summary>
public sealed class PuanlamaServisi
{
    private sealed record IfadeKaydi([property: System.Text.Json.Serialization.JsonPropertyName("ifade")] string Yazi, int Agirlik);
    private sealed record KuralKaydi(string[] A, string[] B, int Uzaklik, int Agirlik);
    private sealed record Dosya(IfadeKaydi[] Ifadeler, KuralKaydi[] Kurallar);

    private const int EnCokEslesme = 512;

    private readonly Trie _trie = new();
    private readonly IfadeKaydi[] _ifadeler;
    private readonly KuralKaydi[] _kurallar;
    private readonly KayitTablosu<string> _sozler = new();      // trie'deki numara -> yazının kendisi
    private readonly int[] _agirlik;                            // numara -> tek başına ağırlığı (yalnızca kuralda geçiyorsa 0)
    private readonly int[][] _a, _b;                            // kural -> gruplarının trie numaraları

    public PuanlamaServisi(string dosya)
    {
        var d = Json.Oku<Dosya>(dosya);
        (_ifadeler, _kurallar) = (d.Ifadeler, d.Kurallar);
        var agirlik = new int[4096];
        foreach (var i in _ifadeler) { var no = Kaydet(i.Yazi); agirlik[no] = Math.Max(agirlik[no], i.Agirlik); }
        (_a, _b) = (new int[_kurallar.Length][], new int[_kurallar.Length][]);
        for (var k = 0; k < _kurallar.Length; k++) (_a[k], _b[k]) = (Grup(_kurallar[k].A), Grup(_kurallar[k].B));
        _agirlik = agirlik[..(_sozler.Sayi + 1)];
    }

    public int IfadeSayisi => _ifadeler.Length;
    public int KuralSayisi => _kurallar.Length;
    public long TrieAdimi => _trie.Adim;

    private int Kaydet(string yazi)
    {
        var no = _trie.Ekle(Sadelestir(yazi), _sozler.Sayi + 1);
        if (no > _sozler.Sayi) _sozler.Ekle(yazi);
        return no;
    }

    private int[] Grup(string[] sozler)
    {
        var g = new int[sozler.Length];
        for (var i = 0; i < g.Length; i++) g[i] = Kaydet(sozler[i]);
        return g;
    }

    /// <summary>Küçük harfe çevirir, ğ-g, ş-s gibi harfleri eşitler, noktalama yerine tek boşluk koyar. "GÖĞÜS  ağrısı!" -> "gogus agrisi"</summary>
    public static string Sadelestir(string metin)
    {
        var s = new StringBuilder(metin.Length);
        foreach (var h in metin)
        {
            var c = h switch
            {
                'ç' or 'Ç' => 'c', 'ğ' or 'Ğ' => 'g', 'ı' or 'I' or 'İ' or 'î' or 'Î' => 'i', 'ö' or 'Ö' => 'o', 'ş' or 'Ş' => 's',
                'ü' or 'Ü' or 'û' or 'Û' => 'u', 'â' or 'Â' => 'a', >= 'A' and <= 'Z' => (char)(h + 32), _ => h,
            };
            if (c is (>= 'a' and <= 'z') or (>= '0' and <= '9')) s.Append(c);
            else if (s.Length > 0 && s[^1] != ' ') s.Append(' ');
        }
        if (s.Length > 0 && s[^1] == ' ') s.Length--;
        return s.ToString();
    }

    public (int Puan, string? Ifade) Puanla(string metin)
    {
        Span<Eslesme> bulunan = new Eslesme[EnCokEslesme];
        bulunan = bulunan[.._trie.Ara(Sadelestir(metin), bulunan)];
        var (puan, ifade) = (0, (string?)null);
        foreach (var e in bulunan)
            if (_agirlik[e.IfadeNo] > puan) (puan, ifade) = (_agirlik[e.IfadeNo], _sozler[e.IfadeNo]);
        for (var k = 0; k < _kurallar.Length; k++)
        {
            if (_kurallar[k].Agirlik <= puan) continue;
            foreach (var x in bulunan)
            {
                if (!Icinde(_a[k], x.IfadeNo)) continue;
                foreach (var y in bulunan)
                    if (Math.Abs(x.Kelime - y.Kelime) <= _kurallar[k].Uzaklik && Icinde(_b[k], y.IfadeNo) && _kurallar[k].Agirlik > puan)
                        (puan, ifade) = (_kurallar[k].Agirlik, $"{_sozler[x.IfadeNo]} + {_sozler[y.IfadeNo]}");
            }
        }
        return (puan, ifade);
    }

    private static bool Icinde(int[] grup, int no) { foreach (var g in grup) if (g == no) return true; return false; }
}
