using System.Diagnostics;
using Vy.Sunucu.Modeller;
using Vy.Yapilar;

namespace Vy.Sunucu.Motor;

/// <summary>
/// NE İŞE YARAR: Asıl kayıtlar yalnızca buradadır; öteki yapılar kaydın numarasını tutar.
/// Bütün servisler aynı depoyu kullanır ve ona yalnızca VyMotoru'nun kilidi içinde yazar.
/// </summary>
public sealed class Depo(Ayarlar ayar)
{
    public Ayarlar Ayar => ayar;
    public readonly KayitTablosu<Cagri> Cagrilar = new();
    public readonly KayitTablosu<Olay> Olaylar = new();
    public readonly KayitTablosu<Birim> Birimler = new();
    public readonly SistemSaati Saat = new();

    public int Puan(Cagri c) => c.MetinYok ? ayar.BosMetinPuani : Math.Max(c.KelimePuani, c.AnlamPuani ?? 0);

    /// <summary>Olayın puanı, çağrılarının en yüksek puanıdır. Çağrı sayısı puanı artırmaz.</summary>
    public int Puan(Olay o)
    {
        var en = 0;
        for (var d = o.Cagrilar.Ilk; d != null; d = d.Sonraki) en = Math.Max(en, Puan(d.Deger));
        return en;
    }

    /// <summary>Numaradaki olay başka olaya katıldıysa katıldığını bulur. Kapanmışsa null.</summary>
    public Olay? AcikOlay(int no)
    {
        if (!Olaylar.Var(no)) return null;
        var o = Olaylar[no];
        while (o.KatildigiOlay != 0) o = Olaylar[o.KatildigiOlay];
        return o.Kapali ? null : o;
    }

    public bool BirimiVar(Olay o, BirimTuru? tur = null)
    {
        for (var i = 1; i <= Birimler.Sayi; i++)
            if (Birimler[i].OlayNo == o.No && (tur == null || Birimler[i].Tur == tur)) return true;
        return false;
    }

    /// <summary>
    /// Olayın hâlâ beklediği birim türleri. Tür bilinmiyorsa hiç birim atanana kadar üçü de önerilir;
    /// birim atandıysa seçim yönlendiricinindir, eksik sayılmaz.
    /// </summary>
    public BirimTuru[] EksikTurler(Olay o)
    {
        var tur = OlayTurleri.Bul(o.Tur);
        if (tur == null) return BirimiVar(o) ? [] : OlayTurleri.HepsiBirim;
        var adet = 0;
        var eksik = new BirimTuru[tur.Birimler.Length];
        foreach (var t in tur.Birimler) if (!BirimiVar(o, t)) eksik[adet++] = t;
        return eksik[..adet];
    }

    /// <summary>Gereken bütün birimleri atanan olay sıradan çıkar.</summary>
    public bool TamAtandi(Olay o) => BirimiVar(o) && EksikTurler(o).Length == 0;
}

/// <summary>
/// Veri setindeki zamanlar kurgusal olduğu için bekleme bilgisayarın saatiyle değil bu saatle ölçülür:
/// son yüklenen çağrının zamanından başlar ve gerçek hızda ilerler.
/// </summary>
public sealed class SistemSaati
{
    private DateTimeOffset _baslangic = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(3));
    private readonly Stopwatch _gecen = new();

    public DateTimeOffset Simdi => _baslangic + _gecen.Elapsed;

    /// <summary>Saat geri gitmez; daha eski bir zaman gelirse yalnızca çalışmaya başlar.</summary>
    public void Ilerlet(DateTimeOffset zaman)
    {
        if (zaman > Simdi) { _baslangic = zaman; _gecen.Restart(); }
        else _gecen.Start();
    }
}
