using Vy.Sunucu.Modeller;
using Vy.Yapilar;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Bir numaranın daha önceki çağrılarını verir. Yalnızca bilgidir; puanı ve sırayı değiştirmez.
/// KULLANDIĞI YAPI: Hash tablosu (telefon -> çağrı listesi).
/// </summary>
public sealed class ArayanServisi
{
    private readonly HashTablosu<string, CiftBagliListe<Cagri>> _cagrilar = new(Karma.Yazi);

    // Aynı numaranın farklı yazılışları birleşsin diye yalnızca rakamlar anahtar olur.
    private static string Anahtar(string telefon)
    {
        var s = "";
        foreach (var h in telefon) if (char.IsAsciiDigit(h)) s += h;
        return s;
    }

    public void Ekle(Cagri c)
    {
        var a = Anahtar(c.Telefon);
        if (a == "") return;
        if (!_cagrilar.Bul(a, out var liste)) _cagrilar.Koy(a, liste = new());
        liste.SonaEkle(c);
    }

    public OncekiCagri[] Oncekiler(Cagri c)
    {
        if (!_cagrilar.Bul(Anahtar(c.Telefon), out var liste)) return [];
        var adet = 0;
        for (var d = liste.Ilk; d != null && d.Deger != c; d = d.Sonraki) adet++;
        var sonuc = new OncekiCagri[adet];
        var i = 0;
        for (var d = liste.Ilk; i < adet; d = d.Sonraki) sonuc[i++] = new(d!.Deger.Zaman, d.Deger.OlayNo, d.Deger.Metin);
        return sonuc;
    }
}
