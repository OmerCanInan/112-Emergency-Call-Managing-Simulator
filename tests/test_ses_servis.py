"""Ses→metin ve arayan servisi testleri (gerçek model yok, sahte çevirici).

Çalıştırma:  uv run python tests/test_ses_servis.py
Gerçek Whisper ölçümü için:  uv run python tests/whisper_olcum.py <ses dosyası>
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from fastapi.testclient import TestClient  # noqa: E402

from vy_calisma.ayar import ayar_yukle  # noqa: E402
from vy_calisma.motor.konum import konum_degerlendir  # noqa: E402
from vy_calisma.servis.uygulama import olustur  # noqa: E402

HATA = 0


def kontrol(ad, kosul):
    global HATA
    print(("TAMAM  " if kosul else "HATA   ") + ad)
    HATA += not kosul


AYAR = ayar_yukle()
ATATURK_UNI = (39.9000, 41.2440)        # hizmet alanının içinde
ISTANBUL = (41.0082, 28.9784)

# ---------------------------------------------------------------- konum kuralları
k = konum_degerlendir(*ATATURK_UNI, 25, AYAR)
kontrol(f"Erzurum içi, ±25 m → içerde, belirsiz değil ('{k['mesaj']}')", k["durum"] == "icerde" and not k["belirsiz"])
k = konum_degerlendir(*ATATURK_UNI, 900, AYAR)
kontrol(f"Erzurum içi, ±900 m → içerde ama belirsiz ('{k['mesaj']}')", k["durum"] == "icerde" and k["belirsiz"])
k = konum_degerlendir(*ISTANBUL, 10, AYAR)
kontrol("İstanbul → dışarıda (elenir)", k["durum"] == "disarida")
k = konum_degerlendir(None, None, None, AYAR)
kontrol("konum yok → elenmez, 'yok' ve belirsiz", k["durum"] == "yok" and k["belirsiz"])
k = konum_degerlendir("abc", 41.2, 10, AYAR)
kontrol("bozuk konum → 'yok' (çağrı yine alınır)", k["durum"] == "yok")
kontrol("test çağrılarının 1000 konumunun hepsi hizmet alanında",
        all(konum_degerlendir(c["konum"]["lat"], c["konum"]["lon"], 10, AYAR)["durum"] == "icerde"
            for c in __import__("json").loads((Path(__file__).resolve().parents[1] / "veri" / "test_cagrilari.json")
                                               .read_text(encoding="utf-8"))["cagrilar"]))


# ---------------------------------------------------------------- servis (sahte çevirici)
class Sahte:
    cihaz = "sahte"

    def __init__(self):
        self.gelen = []

    def cevir(self, ses):
        self.gelen.append(ses)
        return {"metin": "Babam göğsünü tutup yere yığıldı", "ses_sn": 4.2, "isleme_ms": 5, "guven": 0.9,
                "cihaz": self.cihaz}


sahte = Sahte()
ist = TestClient(olustur(AYAR, cevirici=sahte))
kontrol("GET / → arayan sayfası", ist.get("/").status_code == 200 and "112" in ist.get("/").text)
kontrol("GET /saglik → hazir", ist.get("/saglik").json()["durum"] == "hazir")
kontrol("POST /konum → içerde", ist.post("/konum", json={"lat": ATATURK_UNI[0], "lon": ATATURK_UNI[1],
                                                         "dogruluk": 20}).json()["durum"] == "icerde")

SES = b"\x1aE\xdf\xa3sahte-webm"
y = ist.post("/cagri", files={"ses": ("ses.webm", SES, "audio/webm")},
             data={"lat": ATATURK_UNI[0], "lon": ATATURK_UNI[1], "dogruluk": 20})
kontrol(f"çağrı alındı: {y.json().get('cagri_id')} · '{y.json().get('metin')}'",
        y.status_code == 200 and y.json()["durum"] == "alindi" and y.json()["cagri_id"] == "C000001")
kontrol("ses çeviriciye olduğu gibi gitti (diske yazılmadan)", sahte.gelen[-1] == SES)
y2 = ist.post("/cagri", files={"ses": ("ses.webm", SES, "audio/webm")})
kontrol("konumsuz çağrı elenmiyor, numarası artıyor (C000002), konum 'yok'",
        y2.status_code == 200 and y2.json()["cagri_id"] == "C000002" and y2.json()["konum"]["durum"] == "yok")
y3 = ist.post("/cagri", files={"ses": ("ses.webm", SES, "audio/webm")},
              data={"lat": ISTANBUL[0], "lon": ISTANBUL[1], "dogruluk": 10})
kontrol(f"Erzurum dışı çağrı elendi (403) ve çeviriye gitmedi: '{y3.json().get('mesaj', '')[:45]}…'",
        y3.status_code == 403 and y3.json()["durum"] == "elendi" and len(sahte.gelen) == 2)
y4 = ist.post("/cagri", files={"ses": ("ses.webm", b"", "audio/webm")})
kontrol("boş ses → bos_ses hatası", y4.status_code == 400 and y4.json()["hata"]["kod"] == "bos_ses")
y5 = ist.post("/cagri", files={"ses": ("ses.webm", b"x" * (AYAR["ses"]["en_buyuk_bayt"] + 1), "audio/webm")})
kontrol("çok büyük ses → cok_buyuk hatası", y5.status_code == 400 and y5.json()["hata"]["kod"] == "cok_buyuk")


class Bozuk(Sahte):
    def cevir(self, ses):
        raise RuntimeError("Babam nefes alamıyor")          # hata içinde metin olsa bile dışarı sızmamalı


yb = TestClient(olustur(AYAR, cevirici=Bozuk())).post("/cagri", files={"ses": ("s.webm", SES, "audio/webm")})
kontrol("çeviri hatası → 500 'cevrilemedi', hata mesajında metin yok",
        yb.status_code == 500 and yb.json()["hata"]["kod"] == "cevrilemedi" and "nefes" not in yb.text)


def yavas():
    import time
    time.sleep(3)
    return Sahte()


with TestClient(olustur(AYAR, yukleyici=yavas)) as ist2:
    kontrol("model yüklenirken /saglik → yukleniyor", ist2.get("/saglik").json()["durum"] == "yukleniyor")
    yy = ist2.post("/cagri", files={"ses": ("s.webm", SES, "audio/webm")})
    kontrol("model yüklenirken çağrı → 503 model_yok", yy.status_code == 503 and yy.json()["hata"]["kod"] == "model_yok")

print(f"\n{'HEPSİ GEÇTİ' if HATA == 0 else f'{HATA} HATA'}")
sys.exit(1 if HATA else 0)
