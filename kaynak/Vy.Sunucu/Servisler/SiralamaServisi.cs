using Vy.Sunucu.Modeller;
using Vy.Sunucu.Motor;
using Vy.Yapilar;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Bekleyen olayların sırasını tutar ve ekrandaki listeyi verir.
/// KULLANDIĞI YAPI: OncelikSirasi (ilk 20 için eklemeli sıralama, kalanlar için indeksli heap).
/// Öncelik = puan + hız x bekleme. Bekleme herkes için aynı hızla arttığından sırada "puan - hız x geliş dakikası" saklanır;
/// bu değer zamanla değişmez ve 10.000 kaydı her dakika güncellemek gerekmez.
/// </summary>
public sealed class SiralamaServisi(Depo depo)
{
    private static readonly DateTimeOffset Baslangic = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private OncelikSirasi _sira = new(depo.Ayar.EkrandakiOlay);

    public int Sayi => _sira.Sayi;
    public long Karsilastirma => _sira.Karsilastirma;
    public bool Icerir(Olay o) => _sira.Icerir(o.No);
    public bool IkiYerde(Olay o) => _sira.ListedeMi(o.No) && _sira.HeapteMi(o.No);
    public bool HeapteMi(Olay o) => _sira.HeapteMi(o.No);

    /// <summary>Sırada saklanan, zamanla değişmeyen değer.</summary>
    public double SabitOncelik(Olay o) => depo.Puan(o) - depo.Ayar.BeklemeHizi * (o.Ilk.Zaman - Baslangic).TotalMinutes;

    /// <summary>Olay açıksa ve birim bekliyorsa sıradaki yerini günceller, değilse sıradan çıkarır.</summary>
    public void Guncelle(Olay o)
    {
        _sira.Cikar(o.No);
        if (o.Acik && !depo.TamAtandi(o)) _sira.Ekle(o.No, SabitOncelik(o), o.Ilk.Zaman.UtcTicks);
    }

    /// <summary>Ekrandaki olaylar, en öncelikli önde.</summary>
    public Olay[] Ekrandakiler()
    {
        var o = new Olay[_sira.ListeSayisi];
        for (var i = 0; i < o.Length; i++) o[i] = depo.Olaylar[_sira.Listede(i)];
        return o;
    }

    public void Bosalt() => _sira = new(depo.Ayar.EkrandakiOlay);
}
