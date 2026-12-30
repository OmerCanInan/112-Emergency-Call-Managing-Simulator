using System.Text.Json;
using Vy.Yapilar;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Çağrının asılsız olma olasılığını hesaplar. İşaret puanı, sırayı ve öneriyi değiştirmez.
/// NASIL: Metin 3, 4 ve 5 harflik parçalara ayrılır; parçaların öğrenilmiş ağırlıkları toplanır, lojistik fonksiyon 0-1 arası olasılığa çevirir.
/// KULLANDIĞI YAPI: Hash tablosu (parça -> ağırlık). Ağırlıkları asilsizlik/egit.py öğrenir.
/// </summary>
public sealed class AsilsizlikServisi
{
    private readonly HashTablosu<string, double> _agirlik = new(Karma.Yazi);
    private readonly double _sapma, _esik;

    /// <summary>Model okunamazsa Hazir yanlış olur; işaret gösterilmez, çağrı akışı sürer.</summary>
    public bool Hazir { get; }
    public double Esik => _esik;

    public AsilsizlikServisi(string dosya)
    {
        try
        {
            using var d = JsonDocument.Parse(File.ReadAllBytes(dosya));
            _sapma = d.RootElement.GetProperty("sapma").GetDouble();
            _esik = d.RootElement.GetProperty("esik").GetDouble();
            foreach (var p in d.RootElement.GetProperty("agirliklar").EnumerateObject()) _agirlik.Koy(p.Name, p.Value.GetDouble());
            Hazir = true;
        }
        catch (Exception h) when (h is IOException or JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException) { }
    }

    public double Olasilik(string metin)
    {
        var s = $" {PuanlamaServisi.Sadelestir(metin)} ";
        var (toplam, adet) = (0.0, 0);
        for (var n = 3; n <= 5; n++)
            for (var i = 0; i + n <= s.Length; i++, adet++)
                if (_agirlik.Bul(s.Substring(i, n), out var w)) toplam += w;
        return 1 / (1 + Math.Exp(-(_sapma + toplam / Math.Sqrt(Math.Max(adet, 1)))));
    }

    public bool AsilsizOlabilir(string metin) => Hazir && metin != "" && Olasilik(metin) >= _esik;
}
