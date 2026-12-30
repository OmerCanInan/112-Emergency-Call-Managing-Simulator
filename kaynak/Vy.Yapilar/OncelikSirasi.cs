namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Bekleyen olayların sırası. En öncelikli 20'si sıralı listede, kalanlar heap'te durur; bir kayıt ikisinde birden olmaz.
/// KULLANAN: SiralamaServisi.
/// ADIM: Ekleme ve çıkarma en çok 20 + log n.
/// Burada önceliği BÜYÜK olan üsttedir; içerideki yapılar küçüğü üstte tuttuğu için anahtar eksiyle saklanır.
/// </summary>
public sealed class OncelikSirasi(int ekrandaki = 20)
{
    private readonly SiraliListe _liste = new(ekrandaki);
    private readonly IndeksliHeap _heap = new(1024);

    public int Sayi => _liste.Sayi + _heap.Sayi;
    public int ListeSayisi => _liste.Sayi;
    public long Karsilastirma => _liste.Karsilastirma + _heap.Karsilastirma;

    /// <summary>Ekrandaki sıra: 0 en öncelikli olandır.</summary>
    public int Listede(int sira) => _liste[sira];
    public bool ListedeMi(int no) => _liste.Bul(no) >= 0;
    public bool HeapteMi(int no) => _heap.Icerir(no);
    public bool Icerir(int no) => HeapteMi(no) || ListedeMi(no);

    public void Ekle(int no, double oncelik, long gelis)
    {
        if (_liste.Sayi == _liste.Sinir && !_liste.Once(no, -oncelik, gelis, _liste.Sayi - 1)) { _heap.Ekle(no, -oncelik, gelis); return; }
        _liste.Ekle(no, -oncelik, gelis);
        if (_liste.Sayi <= _liste.Sinir) return;
        var son = _liste.Sayi - 1;                                       // 21. kayıt heap'e iner
        _heap.Ekle(_liste[son], _liste.Anahtar(son), _liste.Ikincil(son));
        _liste.Cikar(son);
    }

    /// <summary>Kaydı bulunduğu yerden çıkarır; listeden çıktıysa heap'in en üstündeki onun yerine gelir.</summary>
    public bool Cikar(int no)
    {
        if (_heap.Icerir(no)) { _heap.Sil(no); return true; }
        var sira = _liste.Bul(no);
        if (sira < 0) return false;
        _liste.Cikar(sira);
        if (_heap.Sayi > 0)
        {
            var ust = _heap.EnUstteki;
            var (a, i) = (_heap.Anahtar(ust), _heap.Ikincil(ust));
            _heap.Sil(ust);
            _liste.Ekle(ust, a, i);
        }
        return true;
    }

    /// <summary>Puanı değişen kayıt çıkarılıp yeni puanıyla yeniden eklenir.</summary>
    public void Degistir(int no, double oncelik, long gelis) { Cikar(no); Ekle(no, oncelik, gelis); }
}
