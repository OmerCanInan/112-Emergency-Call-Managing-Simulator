using Vy.Sunucu.Modeller;
using Vy.Sunucu.Motor;
using Vy.Yapilar;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Aynı olayın çağrılarını bulur, birleştirir ve geri ayırır (belge 3.4.4).
/// KULLANDIĞI YAPI: Kare ızgara (yakındaki açık olaylar), çift bağlı liste (olayın çağrıları).
/// </summary>
public sealed class BirlestirmeServisi(Depo depo, SiralamaServisi siralama)
{
    private KareIzgara _izgara = new(depo.Ayar.BirlestirmeMetre);

    public int IzgaradakiSayi => _izgara.Sayi;
    public long Bakilan => _izgara.Bakilan;
    public bool Izgarada(Olay o) => _izgara.Icerir(o.No);
    public void Bosalt() => _izgara = new(depo.Ayar.BirlestirmeMetre);

    /// <summary>Konumu kesin olan açık olay ızgaraya girer.</summary>
    public void IzgarayaKoy(Olay o)
    {
        if (o.Acik && o.Ilk.KonumKesin) _izgara.Ekle(o.No, HaritaOlcu.X(o.Ilk.Boylam!.Value), HaritaOlcu.Y(o.Ilk.Enlem!.Value));
    }

    public void IzgaradanCikar(Olay o) => _izgara.Sil(o.No);

    /// <summary>
    /// Türü yeni gelen olay için aynı olayı arar: tür aynı, ilk çağrılar arası en çok 100 metre ve 15 dakika.
    /// Konum belirsizse, tür "acil değil" ya da tanınmıyorsa, olay elle ayrılmışsa bakılmaz. Bulunmazsa null.
    /// </summary>
    public Olay? AyniOlay(Olay o)
    {
        if (!o.Acik || o.ElleAyrildi || !o.Ilk.KonumKesin || o.Tur == OlayTurleri.AcilDegil || OlayTurleri.Bul(o.Tur) == null) return null;
        var no = _izgara.EnYakin(HaritaOlcu.X(o.Ilk.Boylam!.Value), HaritaOlcu.Y(o.Ilk.Enlem!.Value), depo.Ayar.BirlestirmeMetre, n =>
        {
            var d = depo.Olaylar[n];
            return d != o && !d.ElleAyrildi && d.Tur == o.Tur && Math.Abs((d.Ilk.Zaman - o.Ilk.Zaman).TotalMinutes) <= depo.Ayar.BirlestirmeDakika;
        });
        return no == 0 ? null : depo.Olaylar[no];
    }

    /// <summary>İki açık olaydan ilk çağrısı eski olan kalır; ötekinin çağrıları ve birimleri ona geçer. Kalan olay döner.</summary>
    public Olay Birlestir(Olay a, Olay b)
    {
        var aEski = a.Ilk.Zaman < b.Ilk.Zaman || (a.Ilk.Zaman == b.Ilk.Zaman && a.No < b.No);
        var (kalan, giden) = aEski ? (a, b) : (b, a);
        while (giden.Cagrilar.Ilk is { } d)
        {
            giden.Cagrilar.Cikar(d);
            kalan.Cagrilar.SonaEkle(d);
            d.Deger.OlayNo = kalan.No;
        }
        for (var i = 1; i <= depo.Birimler.Sayi; i++)
            if (depo.Birimler[i].OlayNo == giden.No) depo.Birimler[i].OlayNo = kalan.No;
        giden.KatildigiOlay = kalan.No;
        IzgaradanCikar(giden);
        siralama.Guncelle(giden);
        siralama.Guncelle(kalan);
        return kalan;
    }

    /// <summary>
    /// Çağrı, şu anki olayına hangi olayla birlikte geldi? Çağrının açtığı olaydan başlanıp katılma zinciri izlenir;
    /// şu anki olaydan bir önceki olay cevaptır. Çağrı zaten kendi olayındaysa 0. Birimler için de aynı kural geçerlidir.
    /// </summary>
    public int Getiren(int kendiOlayi, int simdiki)
    {
        if (kendiOlayi == simdiki) return 0;
        while (depo.Olaylar[kendiOlayi].KatildigiOlay != simdiki) kendiOlayi = depo.Olaylar[kendiOlayi].KatildigiOlay;
        return kendiOlayi;
    }

    /// <summary>Çağrıyı, son birleştirmede birlikte geldiği bütün çağrı ve birimlerle önceki olayına döndürür. Geri açılan olay döner.</summary>
    public Olay? Ayir(Cagri c)
    {
        var simdiki = depo.Olaylar[c.OlayNo];
        var no = Getiren(c.No, simdiki.No);
        if (no == 0 || !simdiki.Acik) return null;
        var donen = depo.Olaylar[no];
        for (var d = simdiki.Cagrilar.Ilk; d != null;)
        {
            var sonraki = d.Sonraki;
            if (Getiren(d.Deger.No, simdiki.No) == no) { simdiki.Cagrilar.Cikar(d); donen.Cagrilar.SonaEkle(d); d.Deger.OlayNo = no; }
            d = sonraki;
        }
        for (var i = 1; i <= depo.Birimler.Sayi; i++)
            if (depo.Birimler[i] is var u && u.OlayNo == simdiki.No && Getiren(u.AtandigiOlay, simdiki.No) == no) u.OlayNo = no;
        (donen.KatildigiOlay, donen.ElleAyrildi) = (0, true);
        IzgarayaKoy(donen);
        siralama.Guncelle(simdiki);
        siralama.Guncelle(donen);
        return donen;
    }

    /// <summary>Elle birleştirmede gösterilecek 8 açık olay: önce aynı türdekiler, sonra yakındakiler.</summary>
    public Olay[] Adaylar(Olay o)
    {
        var (acik, adet) = (new Olay[depo.Olaylar.Sayi], 0);
        for (var i = 1; i <= depo.Olaylar.Sayi; i++) if (depo.Olaylar[i] is var d && d.Acik && d != o) acik[adet++] = d;
        var uzaklik = new double[adet];
        for (var i = 0; i < adet; i++)
        {
            var (a, b) = (o.Ilk, acik[i].Ilk);
            uzaklik[i] = a.Enlem == null || b.Enlem == null ? 1e6
                : Math.Sqrt(Math.Pow(HaritaOlcu.X(a.Boylam!.Value) - HaritaOlcu.X(b.Boylam!.Value), 2) + Math.Pow(HaritaOlcu.Y(a.Enlem.Value) - HaritaOlcu.Y(b.Enlem.Value), 2));
            if (o.Tur == null || acik[i].Tur != o.Tur) uzaklik[i] += 1e7;
        }
        var yer = SecmeliSiralama.EnKucukler(uzaklik, 8);
        var sonuc = new Olay[yer.Length];
        for (var i = 0; i < yer.Length; i++) sonuc[i] = acik[yer[i]];
        return sonuc;
    }
}
