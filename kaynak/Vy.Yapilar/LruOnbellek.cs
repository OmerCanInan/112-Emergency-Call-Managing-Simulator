using System;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Son kullanılan sonuçları saklar; dolunca en uzun süredir kullanılmayanı atar.
/// KULLANAN: RotaServisi (yol süreleri ve çizilen rotalar).
/// NASIL: Hash tablosu kaydı bulur, çift bağlı liste kullanım sırasını tutar (baştaki en yeni).
/// ADIM: Getirme ve koyma ortalama 1.
/// </summary>
public sealed class LruOnbellek<TAnahtar, TDeger>(int kapasite, Func<TAnahtar, uint> karma) where TAnahtar : notnull
{
    private readonly HashTablosu<TAnahtar, CiftBagliListe<(TAnahtar Anahtar, TDeger Deger)>.Dugum> _yer = new(karma);
    private readonly CiftBagliListe<(TAnahtar Anahtar, TDeger Deger)> _sira = new();

    public int Sayi => _sira.Sayi;
    public int Kapasite => kapasite;
    public long Isabet { get; private set; }
    public long Iska { get; private set; }

    public bool Getir(TAnahtar anahtar, out TDeger deger)
    {
        if (!_yer.Bul(anahtar, out var d)) { Iska++; deger = default!; return false; }
        Isabet++;
        _sira.Cikar(d);
        _sira.BasaEkle(d);
        deger = d.Deger.Deger;
        return true;
    }

    public void Koy(TAnahtar anahtar, TDeger deger)
    {
        if (_yer.Bul(anahtar, out var d)) { d.Deger = (anahtar, deger); _sira.Cikar(d); }
        else
        {
            if (_sira.Sayi == kapasite) { _yer.Sil(_sira.Son!.Deger.Anahtar); _sira.Cikar(_sira.Son); }
            d = new((anahtar, deger));
            _yer.Koy(anahtar, d);
        }
        _sira.BasaEkle(d);
    }
}
