"""Dizi: sabit boyutlu bellek bloğu. Bütün veri yapılarımızın tek yapı taşı.

Gerçek bir bilgisayarda dizi, bellekte yan yana duran sabit sayıda hücredir: boyu baştan bellidir,
büyümez, i. hücreye doğrudan (O(1)) gidilir. Python'un list'i ise kendiliğinden büyür ve bunu
gizler. Burada list'i yalnızca "n hücrelik blok" olarak kullanıyoruz; ekleme, silme, büyüme yok.
Bir yapı büyümek isterse yeni bir Dizi açar ve elemanları elle kopyalar (bu maliyet görünür olsun).

Sayaçlar: her okuma ve yazma sayılır. Big-O ölçümlerinde "kaç adım" sorusunun cevabı buradan gelir;
görüntüleyici de son erişilen hücreyi vurgulamak için kullanır.
"""


class Dizi:
    __slots__ = ("_hucre", "boyut", "okuma", "yazma", "son")

    # NE İŞE YARAR: n hücrelik boş (None dolu) bir blok açar.  O(n)
    def __init__(self, boyut: int, ilk=None):
        if not isinstance(boyut, int) or boyut < 0:
            raise ValueError(f"dizi boyutu negatif olmayan bir tam sayı olmalı: {boyut!r}")
        self._hucre = [ilk] * boyut          # tek izinli list kullanımı: sabit blok
        self.boyut = boyut
        self.okuma = 0
        self.yazma = 0
        self.son = -1                         # son erişilen hücre (görüntüleyici için)

    def _kontrol(self, i: int) -> None:
        if not isinstance(i, int) or not 0 <= i < self.boyut:
            raise IndexError(f"dizi dışı erişim: {i} (boyut {self.boyut})")

    # NE İŞE YARAR: i. hücreyi okur.  O(1)
    def oku(self, i: int):
        self._kontrol(i)
        self.okuma += 1
        self.son = i
        return self._hucre[i]

    # NE İŞE YARAR: i. hücreye yazar.  O(1)
    def yaz(self, i: int, deger) -> None:
        self._kontrol(i)
        self.yazma += 1
        self.son = i
        self._hucre[i] = deger

    # NE İŞE YARAR: Sayaçları sıfırlar (ölçümden önce).  O(1)
    def sayac_sifirla(self) -> None:
        self.okuma = self.yazma = 0

    def __len__(self) -> int:
        return self.boyut

    # NE İŞE YARAR: Görüntüleyici ve testler için hücrelerin kopyası (sayaçları değiştirmez).  O(n)
    def goruntu(self) -> tuple:
        return tuple(self._hucre)

    def __repr__(self) -> str:
        return f"Dizi({self.boyut}): {list(self._hucre)}"
