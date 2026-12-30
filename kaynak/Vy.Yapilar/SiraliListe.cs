using System;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: En çok N kaydı, anahtarı küçük olan başta olacak biçimde sıralı tutar. Yeni kayıt eklemeli sıralamayla yerine konur:
/// sondan başlanır, kendisinden sonra gelmesi gerekenler birer yer kaydırılır.
/// KULLANAN: OncelikSirasi (ekrandaki ilk 20 olay).
/// ADIM: Ekleme ve çıkarma en çok N.
/// </summary>
public sealed class SiraliListe(int sinir)
{
    private readonly int[] _no = new int[sinir + 1];
    private readonly double[] _anahtar = new double[sinir + 1];
    private readonly long[] _ikincil = new long[sinir + 1];

    public int Sayi { get; private set; }
    public int Sinir => sinir;
    public long Karsilastirma { get; private set; }
    public int this[int sira] => _no[sira];
    public double Anahtar(int sira) => _anahtar[sira];
    public long Ikincil(int sira) => _ikincil[sira];

    /// <summary>Bu anahtarla gelen kayıt, verilen sıradaki kayıttan önce mi gelir?</summary>
    public bool Once(int no, double anahtar, long ikincil, int sira)
    {
        Karsilastirma++;
        if (anahtar != _anahtar[sira]) return anahtar < _anahtar[sira];
        return ikincil != _ikincil[sira] ? ikincil < _ikincil[sira] : no < _no[sira];
    }

    /// <summary>Kaydı yerine koyar. Liste bir an için sınırı bir aşabilir; fazlasını çağıran çıkarır.</summary>
    public void Ekle(int no, double anahtar, long ikincil)
    {
        if (Sayi > sinir) throw new InvalidOperationException("Liste dolu.");
        var i = Sayi++;
        while (i > 0 && Once(no, anahtar, ikincil, i - 1))
        {
            (_no[i], _anahtar[i], _ikincil[i]) = (_no[i - 1], _anahtar[i - 1], _ikincil[i - 1]);
            i--;
        }
        (_no[i], _anahtar[i], _ikincil[i]) = (no, anahtar, ikincil);
    }

    public int Bul(int no)
    {
        for (var i = 0; i < Sayi; i++) if (_no[i] == no) return i;
        return -1;
    }

    public void Cikar(int sira)
    {
        Sayi--;
        for (var i = sira; i < Sayi; i++) (_no[i], _anahtar[i], _ikincil[i]) = (_no[i + 1], _anahtar[i + 1], _ikincil[i + 1]);
    }
}
