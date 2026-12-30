using Vy.Sunucu.Modeller;
using Vy.Sunucu.Motor;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Birimi olaya atar, başka olaydan aktarır, atamayı geri alır, "olay yerinde" yapar.
/// Her işlem VyMotoru'nun kilidi içinde çağrılır; birimin hâlâ boş olduğu burada yeniden denetlenir, bu yüzden bir birim iki olaya atanamaz.
/// </summary>
public sealed class AtamaServisi(Depo depo, SiralamaServisi siralama)
{
    /// <summary>Atama yapıldıysa null, yapılmadıysa yönlendiriciye gösterilecek neden.</summary>
    public string? Ata(int olayNo, int birimNo, bool ekBirim)
    {
        if (depo.AcikOlay(olayNo) is not { } o) return "Olay kapanmış; birim atanmadı.";
        if (!depo.Birimler.Var(birimNo)) return "Böyle bir birim yok.";
        var u = depo.Birimler[birimNo];
        if (u.Durum != BirimDurumu.Bosta) return $"{u.Ad} az önce başka bir olaya atandı. Öneriler yenilendi.";
        if (!ekBirim && depo.BirimiVar(o, u.Tur)) return $"Bu olaya az önce başka bir birim atandı ({OlayTurleri.Ad(u.Tur)}).";
        (u.Durum, u.OlayNo, u.AtandigiOlay) = (BirimDurumu.Yolda, o.No, o.No);
        siralama.Guncelle(o);
        return null;
    }

    /// <summary>Yoldaki birimi eski olayından alıp yenisine verir. Eski olay, eksik birimi yüzünden kendi önceliğiyle sıraya döner.</summary>
    public string? Aktar(int olayNo, int birimNo, int eskiOlayNo)
    {
        if (depo.AcikOlay(olayNo) is not { } o) return "Olay kapanmış; birim aktarılmadı.";
        if (!depo.Birimler.Var(birimNo)) return "Böyle bir birim yok.";
        var u = depo.Birimler[birimNo];
        if (u.OlayNo == o.No) return $"{u.Ad} zaten bu olayda.";
        if (u.Durum != BirimDurumu.Yolda || u.OlayNo != eskiOlayNo) return $"{u.Ad} az önce durum değiştirdi; aktarılmadı. Liste yenilendi.";
        (u.OlayNo, u.AtandigiOlay) = (o.No, o.No);
        siralama.Guncelle(depo.Olaylar[eskiOlayNo]);
        siralama.Guncelle(o);
        return null;
    }

    public bool GeriAl(int olayNo, int birimNo)
    {
        if (depo.AcikOlay(olayNo) is not { } o || !depo.Birimler.Var(birimNo) || depo.Birimler[birimNo].OlayNo != o.No) return false;
        Bosalt(depo.Birimler[birimNo]);
        siralama.Guncelle(o);
        return true;
    }

    public bool OlayYerinde(int birimNo)
    {
        if (!depo.Birimler.Var(birimNo) || depo.Birimler[birimNo].Durum != BirimDurumu.Yolda) return false;
        depo.Birimler[birimNo].Durum = BirimDurumu.OlayYerinde;
        return true;
    }

    /// <summary>Olay kapanınca bütün birimleri boşa çıkar.</summary>
    public void HepsiniBosalt(Olay o)
    {
        for (var i = 1; i <= depo.Birimler.Sayi; i++) if (depo.Birimler[i].OlayNo == o.No) Bosalt(depo.Birimler[i]);
    }

    private static void Bosalt(Birim u) => (u.Durum, u.OlayNo, u.AtandigiOlay) = (BirimDurumu.Bosta, 0, 0);
}
