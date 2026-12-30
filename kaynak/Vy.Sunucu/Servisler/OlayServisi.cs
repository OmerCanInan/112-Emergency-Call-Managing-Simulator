using Vy.Sunucu.Modeller;
using Vy.Sunucu.Motor;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Olayı ve birimleri ekranın okuyacağı biçime çevirir, olayı kapatır.
/// KULLANDIĞI YAPI: Kayıt tablosu, çift bağlı liste.
/// </summary>
public sealed class OlayServisi(Depo depo, SiralamaServisi siralama, BirlestirmeServisi birlestirme, ArayanServisi arayan, AtamaServisi atama)
{
    private int BeklemeDk(Olay o) => Math.Max(0, (int)(depo.Saat.Simdi - o.Ilk.Zaman).TotalMinutes);

    public static BirimGorunumu Gorunum(Birim u) => new(u.No, u.Ad, u.Tur, u.Istasyon, u.Enlem, u.Boylam, u.Durum, u.OlayNo == 0 ? null : u.OlayNo);

    public OlayOzeti Ozet(Olay o)
    {
        var (puan, dk, eksik, tur) = (depo.Puan(o), BeklemeDk(o), depo.EksikTurler(o), o.Tur);
        var durum = !o.Acik ? OlayDurumu.Kapandi : depo.TamAtandi(o) ? OlayDurumu.Yolda
            : tur != null && BosuOlmayanVar(eksik) ? OlayDurumu.BirimBekliyor : OlayDurumu.Bekliyor;
        return new(o.No, tur, puan, puan + depo.Ayar.BeklemeHizi * dk, o.Cagrilar.Sayi, o.Ilk.Metin, dk, o.Ilk.Enlem, o.Ilk.Boylam, o.Ilk.KonumBelirsiz, durum, eksik);
    }

    private bool BosuOlmayanVar(BirimTuru[] turler)
    {
        foreach (var t in turler)
        {
            var var_ = false;
            for (var i = 1; i <= depo.Birimler.Sayi && !var_; i++) var_ = depo.Birimler[i].Tur == t && depo.Birimler[i].Durum == BirimDurumu.Bosta;
            if (!var_) return true;
        }
        return false;
    }

    public OlayOzeti[] Ozetler(Olay[] olaylar)
    {
        var s = new OlayOzeti[olaylar.Length];
        for (var i = 0; i < s.Length; i++) s[i] = Ozet(olaylar[i]);
        return s;
    }

    /// <summary>Gereken bütün birimleri atanmış açık olaylar, en öncelikli önde. En çok birim sayısı kadar olabilir.</summary>
    public Olay[] Atananlar()
    {
        var (olaylar, adet) = (new Olay[depo.Birimler.Sayi], 0);
        for (var i = 1; i <= depo.Birimler.Sayi; i++)
        {
            if (depo.Birimler[i].OlayNo == 0) continue;
            var o = depo.Olaylar[depo.Birimler[i].OlayNo];
            if (Array.IndexOf(olaylar, o, 0, adet) >= 0 || !depo.TamAtandi(o)) continue;
            var yer = adet++;                                     // eklemeli sıralama
            for (; yer > 0 && siralama.SabitOncelik(o) > siralama.SabitOncelik(olaylar[yer - 1]); yer--) olaylar[yer] = olaylar[yer - 1];
            olaylar[yer] = o;
        }
        return olaylar[..adet];
    }

    public BirimGorunumu[] Birimler(int olayNo = 0)
    {
        var (b, adet) = (new BirimGorunumu[depo.Birimler.Sayi], 0);
        for (var i = 1; i <= b.Length; i++) if (olayNo == 0 || depo.Birimler[i].OlayNo == olayNo) b[adet++] = Gorunum(depo.Birimler[i]);
        return b[..adet];
    }

    /// <summary>Boştaki birimler. Olay verilirse başka olaylara giden ve başka olayların yerinde olan birimler de eklenir.</summary>
    public BosBirim[] BosBirimler(Olay? hepsi = null)
    {
        var (b, adet) = (new BosBirim[depo.Birimler.Sayi], 0);
        for (var i = 1; i <= b.Length; i++)
            if (depo.Birimler[i] is var u && (u.Durum == BirimDurumu.Bosta || (hepsi != null && u.OlayNo != hepsi.No)))
                b[adet++] = new(Gorunum(u), u.Kavsak);
        return b[..adet];
    }

    /// <summary>Kartın öneriler dışındaki bütün içeriği; öneriler yol hesabı istediği için kilidin dışında eklenir.</summary>
    public OlayKartiBilgisi Kart(int istenen, Olay o)
    {
        var (cagrilar, sira) = (new CagriGorunumu[o.Cagrilar.Sayi], 0);
        var (kelime, anlam, metinYok, asilsiz) = (o.Ilk, (int?)null, true, false);
        for (var d = o.Cagrilar.Ilk; d != null; d = d.Sonraki)
        {
            var c = d.Deger;
            if (c.KelimePuani > kelime.KelimePuani) kelime = c;
            if (c.AnlamPuani is { } p && p > (anlam ?? -1)) anlam = p;
            (metinYok, asilsiz) = (metinYok && c.MetinYok, asilsiz || c.AsilsizOlabilir);
            var getiren = birlestirme.Getiren(c.No, o.No);
            var yeni = new CagriGorunumu(c.No, c.Zaman, c.Telefon, c.Metin, getiren == 0 ? null : getiren, arayan.Oncekiler(c));
            var yer = sira++;                                     // çağrılar geliş zamanına göre dizilir
            for (; yer > 0 && cagrilar[yer - 1].Zaman > yeni.Zaman; yer--) cagrilar[yer] = cagrilar[yer - 1];
            cagrilar[yer] = yeni;
        }
        var ozet = Ozet(o);
        var pay = depo.Ayar.BeklemeHizi * ozet.BeklemeDk;
        return new(istenen, ozet, new(kelime.KelimePuani, kelime.Ifade, anlam, metinYok, ozet.BeklemeDk, pay, ozet.Oncelik), asilsiz, cagrilar, Birimler(o.No), []);
    }

    /// <summary>Olayı kapatır: metinler silinir, birimler boşa çıkar, olay sıradan ve ızgaradan çıkar.</summary>
    public void Kapat(Olay o)
    {
        o.Kapali = true;
        for (var d = o.Cagrilar.Ilk; d != null; d = d.Sonraki) (d.Deger.Metin, d.Deger.Ifade) = ("", null);
        atama.HepsiniBosalt(o);
        birlestirme.IzgaradanCikar(o);
        siralama.Guncelle(o);
    }
}
