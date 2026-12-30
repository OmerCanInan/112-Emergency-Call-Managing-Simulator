using Vy.Yapilar;

namespace Vy.Sunucu.Modeller;

/// <summary>Tek bir çağrı. Numarası, kayıt tablosundaki yeridir. Her çağrı kendi numarasını taşıyan bir olayla birlikte açılır.</summary>
public sealed class Cagri
{
    public int No;
    public required DateTimeOffset Zaman;
    public required string Telefon, Metin;
    public double? Enlem, Boylam;
    public bool KonumBelirsiz, MetinYok, AsilsizOlabilir;
    public int Kavsak = -1;                    // konuma en yakın kavşak; konum yoksa -1

    public int KelimePuani;
    public string? Ifade;                      // kelime puanını veren ifade ya da kural
    public string? Tur;                        // BOM'dan gelir
    public int? AnlamPuani;                    // BOM'dan gelir
    public int BomDenemesi;

    public int OlayNo;                         // şu an bağlı olduğu olay
    public CiftBagliListe<Cagri>.Dugum Dugum = null!;   // olayın listesindeki yeri; çıkarırken aranmasın diye saklanır

    public bool KonumKesin => Enlem != null && !KonumBelirsiz;
}

/// <summary>Sıraya giren kayıt. Aynı olayın çağrıları tek olayda toplanır.</summary>
public sealed class Olay
{
    public int No;
    public required Cagri Ilk;                 // olayı açan çağrı; olay ayrılsa da birleşse de değişmez
    public readonly CiftBagliListe<Cagri> Cagrilar = new();
    public int KatildigiOlay;                  // 0 değilse bu olay başka bir olaya katılmıştır
    public bool Kapali, ElleAyrildi;

    public bool Acik => !Kapali && KatildigiOlay == 0;

    /// <summary>İlk çağrının türü; o henüz gelmediyse türü bilinen ilk çağrınınki.</summary>
    public string? Tur
    {
        get
        {
            if (KatildigiOlay == 0 && Ilk.Tur != null) return Ilk.Tur;
            for (var d = Cagrilar.Ilk; d != null; d = d.Sonraki) if (d.Deger.Tur != null) return d.Deger.Tur;
            return null;
        }
    }
}

public sealed class Birim
{
    public required int No;
    public required string Ad, Istasyon;
    public required BirimTuru Tur;
    public required double Enlem, Boylam;
    public int Kavsak;
    public BirimDurumu Durum;
    public int OlayNo;                         // 0: boşta
    public int AtandigiOlay;                   // ilk atandığı olay; birleşen olay ayrılırsa birim oraya döner
}
