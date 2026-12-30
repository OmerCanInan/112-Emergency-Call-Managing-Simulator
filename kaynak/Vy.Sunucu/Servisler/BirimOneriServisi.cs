using Vy.Sunucu.Modeller;
using Vy.Yapilar;

namespace Vy.Sunucu.Servisler;

/// <summary>Listelenecek birim ve bulunduğu kavşak.</summary>
public readonly record struct BosBirim(BirimGorunumu Birim, int Kavsak);

/// <summary>
/// NE İŞE YARAR: Verilen birimleri türlerine ayırır ve her türü yol süresi kısa olandan uzun olana dizer. Hiçbir birim gizlenmez.
/// KULLANDIĞI YAPI: Seçmeli sıralama; süreleri RotaServisi verir.
/// </summary>
public sealed class BirimOneriServisi(RotaServisi rota)
{
    /// <summary>olayKavsagi -1 ise olayın konumu yoktur; birimler süresiz listelenir.</summary>
    public OneriGrubu[] Oner(int olayKavsagi, BirimTuru[] turler, BosBirim[] boslar)
    {
        var (uygun, adet) = (new BosBirim[boslar.Length], 0);
        foreach (var b in boslar) if (Array.IndexOf(turler, b.Birim.Tur) >= 0) uygun[adet++] = b;
        var kavsaklar = new int[adet];
        for (var i = 0; i < adet; i++) kavsaklar[i] = uygun[i].Kavsak;
        var sure = olayKavsagi < 0 || adet == 0 ? new double[adet] : rota.Sureler(olayKavsagi, kavsaklar);

        var gruplar = new OneriGrubu[turler.Length];
        for (var t = 0; t < turler.Length; t++)
        {
            var (yer, n) = (new int[adet], 0);
            for (var i = 0; i < adet; i++) if (uygun[i].Birim.Tur == turler[t]) yer[n++] = i;
            var turSureleri = new double[n];
            for (var i = 0; i < n; i++) turSureleri[i] = sure[yer[i]];
            var secilen = SecmeliSiralama.EnKucukler(turSureleri, n);
            var oneriler = new Oneri[secilen.Length];
            for (var i = 0; i < secilen.Length; i++)
            {
                var sn = turSureleri[secilen[i]];
                oneriler[i] = new(uygun[yer[secilen[i]]].Birim, olayKavsagi < 0 || double.IsInfinity(sn) ? null : (int)Math.Round(sn));
            }
            gruplar[t] = new(turler[t], oneriler);
        }
        return gruplar;
    }
}
