using System;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Her düğüm öncekini ve sonrakini bilir; eldeki düğüm aranmadan çıkarılır.
/// KULLANAN: Olay (olayın çağrıları), ArayanServisi (numaranın çağrıları), LruOnbellek (kullanım sırası), VyMotoru (BOM kuyruğu).
/// ADIM: Başa ekleme, sona ekleme ve düğüm çıkarma 1. Bir değeri aramak n olduğu için düğümün kendisi saklanır.
/// </summary>
public sealed class CiftBagliListe<T>
{
    public sealed class Dugum(T deger)
    {
        public T Deger { get; set; } = deger;
        public Dugum? Onceki { get; internal set; }
        public Dugum? Sonraki { get; internal set; }
        internal CiftBagliListe<T>? Liste;
    }

    public Dugum? Ilk { get; private set; }
    public Dugum? Son { get; private set; }
    public int Sayi { get; private set; }

    public Dugum SonaEkle(T deger) { var d = new Dugum(deger); SonaEkle(d); return d; }

    public void SonaEkle(Dugum d)
    {
        Sahiplen(d);
        d.Onceki = Son;
        if (Son == null) Ilk = d; else Son.Sonraki = d;
        Son = d;
    }

    public void BasaEkle(Dugum d)
    {
        Sahiplen(d);
        d.Sonraki = Ilk;
        if (Ilk == null) Son = d; else Ilk.Onceki = d;
        Ilk = d;
    }

    public void Cikar(Dugum d)
    {
        if (d.Liste != this) throw new InvalidOperationException("Düğüm bu listede değil.");
        if (d.Onceki == null) Ilk = d.Sonraki; else d.Onceki.Sonraki = d.Sonraki;
        if (d.Sonraki == null) Son = d.Onceki; else d.Sonraki.Onceki = d.Onceki;
        (d.Onceki, d.Sonraki, d.Liste) = (null, null, null);
        Sayi--;
    }

    private void Sahiplen(Dugum d)
    {
        if (d.Liste != null) throw new InvalidOperationException("Düğüm zaten bir listede.");
        d.Liste = this;
        Sayi++;
    }
}
