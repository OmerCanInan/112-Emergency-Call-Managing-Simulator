using System;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: En küçük anahtarı hep üstte tutar. Her numaranın heap'teki yerini ayrı bir dizide sakladığı için
/// aradaki bir kaydı aramadan siler ya da anahtarını değiştirir.
/// KULLANAN: OncelikSirasi (bekleyen olaylar), YolAgi (Dijkstra ve A*).
/// ADIM: Üsttekine bakma 1; ekleme, çıkarma, silme ve değiştirme en çok log n düzey.
/// Büyük önceliği üstte isteyen, anahtarı eksi işaretle verir. Anahtarlar eşitse ikincil değeri, o da eşitse numarası küçük olan üsttedir.
/// </summary>
public sealed class IndeksliHeap
{
    private int[] _heap = new int[16];          // heap'teki yer -> numara
    private int[] _yer;                         // numara -> heap'teki yer + 1 (0: heap'te yok)
    private double[] _anahtar;
    private long[] _ikincil;

    public IndeksliHeap(int enBuyukNo = 16)
    {
        _yer = new int[enBuyukNo + 1];
        _anahtar = new double[enBuyukNo + 1];
        _ikincil = new long[enBuyukNo + 1];
    }

    public int Sayi { get; private set; }

    /// <summary>Yapılan karşılaştırma sayısı (ölçüm için).</summary>
    public long Karsilastirma { get; private set; }

    public bool Icerir(int no) => no >= 0 && no < _yer.Length && _yer[no] != 0;
    public int EnUstteki => Sayi > 0 ? _heap[0] : throw new InvalidOperationException("Heap boş.");
    public double Anahtar(int no) => _anahtar[no];
    public long Ikincil(int no) => _ikincil[no];

    public void Ekle(int no, double anahtar, long ikincil = 0)
    {
        if (Icerir(no)) throw new InvalidOperationException($"{no} zaten heap'te.");
        if (no >= _yer.Length)
        {
            var boy = Math.Max(no + 1, _yer.Length * 2);
            Array.Resize(ref _yer, boy); Array.Resize(ref _anahtar, boy); Array.Resize(ref _ikincil, boy);
        }
        if (Sayi == _heap.Length) Array.Resize(ref _heap, Sayi * 2);
        _anahtar[no] = anahtar;
        _ikincil[no] = ikincil;
        Koy(Sayi++, no);
        YukariTasi(Sayi - 1);
    }

    public int UsttekiniAl()
    {
        var no = EnUstteki;
        Sil(no);
        return no;
    }

    /// <summary>Kaydı bulunduğu yerden çıkarır: son kayıt onun yerine geçer, sonra yukarı ya da aşağı taşınır.</summary>
    public void Sil(int no)
    {
        if (!Icerir(no)) throw new InvalidOperationException($"{no} heap'te yok.");
        var yer = _yer[no] - 1;
        var son = _heap[--Sayi];
        _yer[no] = 0;
        if (son == no) return;
        Koy(yer, son);
        YukariTasi(yer);
        AsagiTasi(_yer[son] - 1);
    }

    public void Degistir(int no, double anahtar)
    {
        if (!Icerir(no)) throw new InvalidOperationException($"{no} heap'te yok.");
        _anahtar[no] = anahtar;
        YukariTasi(_yer[no] - 1);
        AsagiTasi(_yer[no] - 1);
    }

    private void Koy(int yer, int no) { _heap[yer] = no; _yer[no] = yer + 1; }

    private bool Once(int a, int b)
    {
        Karsilastirma++;
        if (_anahtar[a] != _anahtar[b]) return _anahtar[a] < _anahtar[b];
        return _ikincil[a] != _ikincil[b] ? _ikincil[a] < _ikincil[b] : a < b;
    }

    private void YukariTasi(int yer)
    {
        var no = _heap[yer];
        while (yer > 0 && Once(no, _heap[(yer - 1) / 2]))
        {
            Koy(yer, _heap[(yer - 1) / 2]);
            yer = (yer - 1) / 2;
        }
        Koy(yer, no);
    }

    private void AsagiTasi(int yer)
    {
        var no = _heap[yer];
        while (2 * yer + 1 < Sayi)
        {
            var cocuk = 2 * yer + 1;
            if (cocuk + 1 < Sayi && Once(_heap[cocuk + 1], _heap[cocuk])) cocuk++;
            if (!Once(_heap[cocuk], no)) break;
            Koy(yer, _heap[cocuk]);
            yer = cocuk;
        }
        Koy(yer, no);
    }
}
