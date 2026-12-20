"""Dizi testleri.  Çalıştırma:  uv run python tests/test_dizi.py"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from vy_calisma.yapilar import Dizi  # noqa: E402

HATA = 0


def kontrol(ad, kosul):
    global HATA
    print(("TAMAM  " if kosul else "HATA   ") + ad)
    HATA += not kosul


d = Dizi(4)
kontrol("yeni dizi None ile dolu, boyu 4", d.goruntu() == (None,) * 4 and len(d) == 4)
d.yaz(2, "T0059")
kontrol("yazılan değer okunuyor", d.oku(2) == "T0059")
kontrol("sayaçlar: 1 yazma, 1 okuma, son hücre 2", (d.yazma, d.okuma, d.son) == (1, 1, 2))
for i in (-1, 4, 1.0):
    try:
        d.oku(i)
        tasti = False
    except IndexError:
        tasti = True
    kontrol(f"dizi dışı erişim engelleniyor: {i!r}", tasti)
try:
    d.ekle = 5                                 # __slots__: yeni alan eklenemez
    kontrol("diziye yeni alan eklenemiyor", False)
except AttributeError:
    kontrol("diziye yeni alan eklenemiyor", True)
kontrol("Dizi büyüyemez: append gibi bir yöntemi yok", not hasattr(d, "append") and not hasattr(d, "ekle"))
d.sayac_sifirla()
kontrol("sayaçlar sıfırlanıyor", (d.okuma, d.yazma) == (0, 0))

print(f"\n{'HEPSİ GEÇTİ' if HATA == 0 else f'{HATA} HATA'}")
sys.exit(1 if HATA else 0)
