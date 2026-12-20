"""Ses servisi testleri (gerçek model yok, sahte çevirici).

Çalıştırma (ses/ klasöründe):  uv run python tests/test_servis.py
Gerçek Whisper ölçümü için:   uv run python tests/whisper_olcum.py <ses dosyası>
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from fastapi.testclient import TestClient  # noqa: E402

from ses_servisi.ayar import ayar_yukle  # noqa: E402
from ses_servisi.servis import olustur  # noqa: E402

HATA = 0


def kontrol(ad, kosul):
    global HATA
    print(("TAMAM  " if kosul else "HATA   ") + ad)
    HATA += not kosul


AYAR = ayar_yukle()


class Sahte:
    cihaz = "sahte"

    def __init__(self):
        self.gelen = []

    def cevir(self, ses):
        self.gelen.append(ses)
        return {"metin": "Babam göğsünü tutup yere yığıldı", "ses_sn": 4.2, "isleme_ms": 5, "guven": 0.9,
                "cihaz": self.cihaz}


SES = b"\x1aE\xdf\xa3sahte-webm"
sahte = Sahte()
ist = TestClient(olustur(AYAR, cevirici=sahte))
kontrol("GET /saglik → hazir", ist.get("/saglik").json() == {"durum": "hazir", "cihaz": "sahte"})
y = ist.post("/cevir", files={"ses": ("ses.webm", SES, "audio/webm")})
kontrol(f"POST /cevir → metin: '{y.json().get('metin')}'", y.status_code == 200 and y.json()["ses_sn"] == 4.2)
kontrol("ses çeviriciye olduğu gibi gitti (diske yazılmadan)", sahte.gelen[-1] == SES)
y = ist.post("/cevir", files={"ses": ("ses.webm", b"", "audio/webm")})
kontrol("boş ses → bos_ses", y.status_code == 400 and y.json()["hata"]["kod"] == "bos_ses")
y = ist.post("/cevir", files={"ses": ("ses.webm", b"x" * (AYAR["ses"]["en_buyuk_bayt"] + 1), "audio/webm")})
kontrol("çok büyük ses → cok_buyuk", y.status_code == 400 and y.json()["hata"]["kod"] == "cok_buyuk")


class Bozuk(Sahte):
    def cevir(self, ses):
        raise RuntimeError("Babam nefes alamıyor")          # hata içinde metin olsa bile dışarı sızmamalı


y = TestClient(olustur(AYAR, cevirici=Bozuk())).post("/cevir", files={"ses": ("s.webm", SES, "audio/webm")})
kontrol("çeviri hatası → 500 cevrilemedi, mesajda metin yok",
        y.status_code == 500 and y.json()["hata"]["kod"] == "cevrilemedi" and "nefes" not in y.text)


def yavas():
    import time
    time.sleep(3)
    return Sahte()


with TestClient(olustur(AYAR, yukleyici=yavas)) as ist2:
    kontrol("model yüklenirken /saglik → yukleniyor", ist2.get("/saglik").json()["durum"] == "yukleniyor")
    y = ist2.post("/cevir", files={"ses": ("s.webm", SES, "audio/webm")})
    kontrol("model yüklenirken /cevir → 503 model_yok", y.status_code == 503 and y.json()["hata"]["kod"] == "model_yok")

print(f"\n{'HEPSİ GEÇTİ' if HATA == 0 else f'{HATA} HATA'}")
sys.exit(1 if HATA else 0)
