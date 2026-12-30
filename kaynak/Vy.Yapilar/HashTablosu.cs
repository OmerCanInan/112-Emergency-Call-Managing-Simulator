using System;
using System.Collections.Generic;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Anahtardan değere tek adımda gider. Aynı kutuya düşen anahtarlar zincirlenir.
/// KULLANAN: ArayanServisi (telefon), KareIzgara (kare numarası), LruOnbellek, AsilsizlikServisi (harf parçası).
/// ADIM: Ekleme, bulma ve silme ortalama 1, en kötü n. Doluluk %75'i geçince kutu sayısı iki katına çıkar.
/// </summary>
public sealed class HashTablosu<TAnahtar, TDeger>(Func<TAnahtar, uint> karma) where TAnahtar : notnull
{
    private static readonly EqualityComparer<TAnahtar> Ayni = EqualityComparer<TAnahtar>.Default;   // yalnızca eşitlik denetimi

    private int[] _kutu = new int[16];               // kutu -> zincirin ilk düğümü + 1
    private int[] _sonraki = new int[16];
    private uint[] _karma = new uint[16];
    private TAnahtar[] _anahtar = new TAnahtar[16];
    private TDeger[] _deger = new TDeger[16];
    private int _uc, _bos;                           // hiç kullanılmamış ilk düğüm; silinen düğümlerin zinciri

    public int Sayi { get; private set; }
    public int KutuSayisi => _kutu.Length;

    /// <summary>Zincirde bakılan düğüm sayısı (ölçüm için).</summary>
    public long Adim { get; private set; }

    private int Dugum(TAnahtar anahtar, uint k)
    {
        for (var i = _kutu[k & (uint)(_kutu.Length - 1)]; i != 0; i = _sonraki[i - 1])
        {
            Adim++;
            if (_karma[i - 1] == k && Ayni.Equals(_anahtar[i - 1], anahtar)) return i - 1;
        }
        return -1;
    }

    public bool Bul(TAnahtar anahtar, out TDeger deger)
    {
        var i = Dugum(anahtar, karma(anahtar));
        deger = i >= 0 ? _deger[i] : default!;
        return i >= 0;
    }

    /// <summary>Anahtar varsa değerini değiştirir, yoksa ekler.</summary>
    public void Koy(TAnahtar anahtar, TDeger deger)
    {
        var k = karma(anahtar);
        var i = Dugum(anahtar, k);
        if (i >= 0) { _deger[i] = deger; return; }
        if (_bos != 0) { i = _bos - 1; _bos = _sonraki[i]; }
        else
        {
            if (_uc == _anahtar.Length) Buyut();
            i = _uc++;
        }
        ref var bas = ref _kutu[k & (uint)(_kutu.Length - 1)];
        (_karma[i], _anahtar[i], _deger[i], _sonraki[i]) = (k, anahtar, deger, bas);
        bas = i + 1;
        if (++Sayi > _kutu.Length / 4 * 3) KutulariBuyut();
    }

    public bool Sil(TAnahtar anahtar)
    {
        var k = karma(anahtar);
        ref var bag = ref _kutu[k & (uint)(_kutu.Length - 1)];
        while (bag != 0)
        {
            Adim++;
            var i = bag - 1;
            if (_karma[i] == k && Ayni.Equals(_anahtar[i], anahtar))
            {
                bag = _sonraki[i];
                (_anahtar[i], _deger[i], _sonraki[i]) = (default!, default!, _bos);
                _bos = i + 1;
                Sayi--;
                return true;
            }
            bag = ref _sonraki[i];
        }
        return false;
    }

    private void Buyut()
    {
        var boy = _anahtar.Length * 2;
        Array.Resize(ref _sonraki, boy); Array.Resize(ref _karma, boy); Array.Resize(ref _anahtar, boy); Array.Resize(ref _deger, boy);
    }

    private void KutulariBuyut()
    {
        var eski = _kutu;
        _kutu = new int[eski.Length * 2];
        foreach (var bas in eski)
            for (int i = bas, sonra; i != 0; i = sonra)
            {
                sonra = _sonraki[i - 1];
                ref var yeni = ref _kutu[_karma[i - 1] & (uint)(_kutu.Length - 1)];
                _sonraki[i - 1] = yeni;
                yeni = i;
            }
    }
}

/// <summary>Anahtarı kutulara dağıtan karma fonksiyonları.</summary>
public static class Karma
{
    /// <summary>FNV-1a: her harfte önce harf karıştırılır, sonra sabit bir asal sayıyla çarpılır.</summary>
    public static uint Yazi(string s)
    {
        var k = 2166136261u;
        foreach (var h in s) k = (k ^ h) * 16777619u;
        return k ^ (k >> 15);
    }

    /// <summary>Ardışık sayılar yan yana kutulara düşmesin diye bitleri karıştırır.</summary>
    public static uint Sayi(long n)
    {
        var x = (ulong)n * 0x9E3779B97F4A7C15UL;
        return (uint)(x >> 32) ^ (uint)x >> 7;
    }
}
