using System.Text;
using System.Text.Json;
using Vy.Sunucu.Modeller;
using Vy.Yapilar;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Birimlerin olaya kaç saniyede varacağını ve haritada çizilecek yolu bulur.
/// KULLANDIĞI YAPI: KD-ağacı (en yakın kavşak), yol ağı ve heap (öneri için tek Dijkstra, tek rota için A*), LRU önbellek.
/// Yol ağı değişmediği için hesap VyMotoru'nun kilidi dışında yapılır; burada yalnızca önbelleğin kendi küçük kilidi vardır.
/// </summary>
public sealed class RotaServisi
{
    private const int SaklananCizim = 100;
    private readonly double[] _x, _y;
    private readonly YolAgi _ag;
    private readonly KdAgaci _agac;
    private readonly LruOnbellek<long, double> _sureler;
    private readonly LruOnbellek<long, RotaCizimi?> _cizimler = new(SaklananCizim, Karma.Sayi);
    private readonly Lock _kilit = new();

    public RotaServisi(string dosya, int kapasite)
    {
        using var d = JsonDocument.Parse(File.ReadAllBytes(dosya));
        var (k, y) = (d.RootElement.GetProperty("kavsaklar"), d.RootElement.GetProperty("yollar"));
        (_x, _y) = (new double[k.GetArrayLength()], new double[k.GetArrayLength()]);
        var i = 0;
        foreach (var n in k.EnumerateArray()) (_x[i], _y[i++]) = (HaritaOlcu.X(n[1].GetDouble()), HaritaOlcu.Y(n[0].GetDouble()));
        var yollar = new Yol[y.GetArrayLength()];
        i = 0;
        foreach (var n in y.EnumerateArray()) yollar[i++] = new(n[0].GetInt32(), n[1].GetInt32(), n[2].GetSingle(), n[3].GetInt32() == 1);
        (_ag, _agac, _sureler) = (new(_x, _y, yollar), new(_x, _y), new(kapasite, Karma.Sayi));
        YolSayisi = yollar.Length;
    }

    public YolAgi Ag => _ag;
    public KdAgaci Agac => _agac;
    public int YolSayisi { get; }
    public (double X, double Y) Kavsak(int k) => (_x[k], _y[k]);
    public (long Isabet, long Iska) Onbellek { get { lock (_kilit) return (_sureler.Isabet, _sureler.Iska); } }

    public int EnYakinKavsak(double enlem, double boylam) => _agac.EnYakin(HaritaOlcu.X(boylam), HaritaOlcu.Y(enlem));

    private long Anahtar(int birimKavsagi, int olayKavsagi) => (long)birimKavsagi * _ag.KavsakSayisi + olayKavsagi;

    /// <summary>Birimlerin olaya varış süresi (sn). Önce önbelleğe bakılır, eksikler tek Dijkstra ile bulunur. Yol yoksa süre sonsuzdur.</summary>
    public double[] Sureler(int olayKavsagi, int[] birimKavsaklari)
    {
        var sure = new double[birimKavsaklari.Length];
        var (eksik, adet) = (new int[sure.Length], 0);
        lock (_kilit)
            for (var i = 0; i < sure.Length; i++)
                if (!_sureler.Getir(Anahtar(birimKavsaklari[i], olayKavsagi), out sure[i])) eksik[adet++] = i;
        if (adet == 0) return sure;

        var baslangic = new int[adet];
        for (var i = 0; i < adet; i++) baslangic[i] = birimKavsaklari[eksik[i]];
        var bulunan = _ag.OlayaSureler(olayKavsagi, baslangic);
        lock (_kilit)
            for (var i = 0; i < adet; i++)
            {
                sure[eksik[i]] = bulunan[i];
                _sureler.Koy(Anahtar(baslangic[i], olayKavsagi), bulunan[i]);
            }
        return sure;
    }

    /// <summary>Birimin kavşağından olayın kavşağına en kısa yol, SVG çizgisi olarak. Yol yoksa null.</summary>
    public RotaCizimi? Rota(int birimKavsagi, int olayKavsagi)
    {
        var a = Anahtar(birimKavsagi, olayKavsagi);
        lock (_kilit) if (_cizimler.Getir(a, out var hazir)) return hazir;
        var (sn, yol) = _ag.Rota(birimKavsagi, olayKavsagi);
        RotaCizimi? cizim = null;
        if (yol.Length > 0)
        {
            var s = new StringBuilder();
            foreach (var k in yol) s.Append(s.Length == 0 ? 'M' : 'L').Append((int)Math.Round(_x[k])).Append(' ').Append((int)Math.Round(_y[k]));
            cizim = new(s.ToString(), (int)Math.Round(sn));
        }
        lock (_kilit) _cizimler.Koy(a, cizim);
        return cizim;
    }
}
