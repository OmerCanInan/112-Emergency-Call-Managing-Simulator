using System;

namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Kayıtları numarayla saklar. Numara 1'den başlar ve kaydın dizideki yeridir; bu yüzden arama yapılmaz.
/// KULLANAN: Depo (çağrılar, olaylar, birimler).
/// ADIM: Getirme 1. Ekleme ortalama 1; dizi dolunca iki katına çıkar ve o tek eklemede bütün kayıtlar taşınır.
/// </summary>
public sealed class KayitTablosu<T> where T : class
{
    private T[] _kayitlar = new T[16];

    public int Sayi { get; private set; }

    /// <summary>Büyüme sırasında taşınan kayıtların toplamı (ölçüm için).</summary>
    public long Tasima { get; private set; }

    /// <summary>Kaydı sona ekler, numarasını döndürür.</summary>
    public int Ekle(T kayit)
    {
        if (Sayi == _kayitlar.Length)
        {
            var yeni = new T[Sayi * 2];
            for (var i = 0; i < Sayi; i++) yeni[i] = _kayitlar[i];
            Tasima += Sayi;
            _kayitlar = yeni;
        }
        _kayitlar[Sayi] = kayit;
        return ++Sayi;
    }

    public bool Var(int no) => no >= 1 && no <= Sayi;

    public T this[int no] => Var(no) ? _kayitlar[no - 1] : throw new ArgumentOutOfRangeException(nameof(no), $"{no} numaralı kayıt yok.");
}
