using System;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Bir noktanın çevresindeki açık olayları, bütün olayları gezmeden bulur.
/// KULLANAN: BirlestirmeServisi.
/// NASIL: Düzlem 100 metrelik karelere bölünür. Her kare, içindeki olayların bağlı zinciridir; karelerin başı hash tablosunda durur, boş kare yer kaplamaz.
/// ADIM: Ekleme ve silme ortalama 1; arama 9 karedeki olay sayısı kadar.
/// </summary>
public sealed class KareIzgara(double kareBoyu)
{
    private readonly HashTablosu<long, int> _kare = new(Karma.Sayi);    // kare -> zincirin ilk olayı
    private double[] _x = new double[16], _y = new double[16];
    private int[] _once = new int[16], _sonra = new int[16];
    private bool[] _var = new bool[16];

    public int Sayi { get; private set; }

    /// <summary>Uzaklığı hesaplanan olay sayısı (ölçüm için).</summary>
    public long Bakilan { get; private set; }

    private long Kare(double x, double y, int dx = 0, int dy = 0) =>
        ((long)Math.Floor(x / kareBoyu) + dx) * 1_000_003L + (long)Math.Floor(y / kareBoyu) + dy;

    public bool Icerir(int no) => no >= 0 && no < _var.Length && _var[no];

    public void Ekle(int no, double x, double y)
    {
        if (no >= _var.Length)
        {
            var boy = Math.Max(no + 1, _var.Length * 2);
            Array.Resize(ref _x, boy); Array.Resize(ref _y, boy); Array.Resize(ref _once, boy); Array.Resize(ref _sonra, boy); Array.Resize(ref _var, boy);
        }
        if (_var[no]) throw new InvalidOperationException($"{no} zaten ızgarada.");
        var k = Kare(x, y);
        _kare.Bul(k, out var bas);
        (_x[no], _y[no], _once[no], _sonra[no], _var[no]) = (x, y, 0, bas, true);
        if (bas != 0) _once[bas] = no;
        _kare.Koy(k, no);
        Sayi++;
    }

    public bool Sil(int no)
    {
        if (!Icerir(no)) return false;
        if (_sonra[no] != 0) _once[_sonra[no]] = _once[no];
        if (_once[no] != 0) _sonra[_once[no]] = _sonra[no];
        else if (_sonra[no] != 0) _kare.Koy(Kare(_x[no], _y[no]), _sonra[no]);
        else _kare.Sil(Kare(_x[no], _y[no]));
        _var[no] = false;
        Sayi--;
        return true;
    }

    /// <summary>
    /// Yarıçap içindeki olaylardan koşula uyan en yakınını döndürür, yoksa 0. Yarıçap kare boyunu geçemez.
    /// Uzaklık eşitse numarası küçük olan seçilir.
    /// </summary>
    public int EnYakin(double x, double y, double yaricap, Func<int, bool> uygun)
    {
        if (yaricap > kareBoyu) throw new ArgumentException("Yarıçap kare boyundan büyük olamaz.");
        var (secilen, enAz) = (0, double.MaxValue);
        for (var dx = -1; dx <= 1; dx++)
            for (var dy = -1; dy <= 1; dy++)
            {
                if (!_kare.Bul(Kare(x, y, dx, dy), out var no)) continue;
                for (; no != 0; no = _sonra[no])
                {
                    Bakilan++;
                    var u = Math.Sqrt((_x[no] - x) * (_x[no] - x) + (_y[no] - y) * (_y[no] - y));
                    if (u > yaricap || u > enAz || (u == enAz && no > secilen) || !uygun(no)) continue;
                    (secilen, enAz) = (no, u);
                }
            }
        return secilen;
    }
}
