"""VY servisi (şimdilik: arayan uygulaması + ses→metin).

Çalıştırma:
  uv run python -m vy_calisma.servis            ← yalnızca bu bilgisayar: http://127.0.0.1:8200
  uv run python -m vy_calisma.servis --ag       ← telefonlar da bağlanır: https://<bilgisayarın IP'si>:8200
                                                  (calisma/sertifika/ içinde mkcert sertifikası gerekir)

Uçlar:
  GET  /           → arayan sayfası (web/arayan.html)
  GET  /saglik     → {"durum": "hazir" | "yukleniyor" | "model_yok", "cihaz"}
  POST /konum      → {lat, lon, dogruluk} → konum değerlendirmesi (sayfa, kayda başlamadan sorar)
  POST /cagri      → çok parçalı form: ses (dosya), lat, lon, dogruluk → çağrı numarası + metin

Gizlilik: ses diske yazılmaz; erişim kaydı kapalı; hata mesajlarında metin yok.
Sonraki adım (akış 1. madde): /cagri'nin sonucu ana kayıt tablosuna (hash) yazılacak.
"""

import argparse
import threading
from contextlib import asynccontextmanager
from typing import Callable, Optional

from fastapi import FastAPI, File, Form, UploadFile
from fastapi.responses import FileResponse, JSONResponse
from pydantic import BaseModel

from ..ayar import KOK, ayar_yukle
from ..motor.konum import konum_degerlendir

ARAYAN_SAYFASI = KOK / "web" / "arayan.html"


class KonumIstegi(BaseModel):
    lat: Optional[float] = None
    lon: Optional[float] = None
    dogruluk: Optional[float] = None


def hata(kod: str, mesaj: str, http: int) -> JSONResponse:
    return JSONResponse({"durum": "hata", "hata": {"kod": kod, "mesaj": mesaj}}, status_code=http)


# NE İŞE YARAR: Servisi kurar. cevirici verilirse (testler) model yüklenmez.
#   yukleyici: gerçek çalıştırmada SesCevirici'yi kuran fonksiyon (arka planda çalışır).
def olustur(ayar: dict = None, cevirici=None, yukleyici: Callable = None) -> FastAPI:
    ayar = ayar or ayar_yukle()
    durum = {"hazir": cevirici is not None, "sorun": None}
    parca = {"cevirici": cevirici}
    kilit = threading.Lock()              # ekran kartında aynı anda tek çeviri
    sayac = {"n": 0}
    sayac_kilidi = threading.Lock()

    def yukle():
        try:
            if yukleyici is None:
                from ..ses.whisper import SesCevirici
                parca["cevirici"] = SesCevirici(ayar)
            else:
                parca["cevirici"] = yukleyici()
            c = parca["cevirici"]
            print(f"Whisper hazır (cihaz: {c.cihaz})" + (f" · ekran kartı kullanılamadı: {c.cuda_hatasi}"
                                                         if getattr(c, "cuda_hatasi", None) else ""))
            durum["hazir"] = True
        except Exception as e:
            durum["sorun"] = f"{type(e).__name__}: {e}"
            print(f"Whisper yüklenemedi: {durum['sorun']}")

    @asynccontextmanager
    async def yasam(_uygulama):
        if not durum["hazir"]:
            threading.Thread(target=yukle, name="whisper-yukleme", daemon=True).start()
        yield

    uyg = FastAPI(title="VY servisi", docs_url=None, redoc_url=None, lifespan=yasam)

    @uyg.get("/")
    def arayan_sayfasi():
        return FileResponse(ARAYAN_SAYFASI, media_type="text/html; charset=utf-8")

    @uyg.get("/saglik")
    def saglik():
        if durum["hazir"]:
            return {"durum": "hazir", "cihaz": getattr(parca["cevirici"], "cihaz", None)}
        return {"durum": "model_yok" if durum["sorun"] else "yukleniyor", "cihaz": None}

    @uyg.post("/konum")
    def konum(istek: KonumIstegi):
        return konum_degerlendir(istek.lat, istek.lon, istek.dogruluk, ayar)

    # NE İŞE YARAR: Çağrıyı alır: konum kontrolü → ses → metin.
    @uyg.post("/cagri")
    def cagri(ses: UploadFile = File(...), lat: Optional[float] = Form(None),
              lon: Optional[float] = Form(None), dogruluk: Optional[float] = Form(None)):
        k = konum_degerlendir(lat, lon, dogruluk, ayar)
        if k["durum"] == "disarida":
            return JSONResponse({"durum": "elendi", "konum": k, "mesaj": k["mesaj"]}, status_code=403)
        veri = ses.file.read(ayar["ses"]["en_buyuk_bayt"] + 1)
        if not veri:
            return hata("bos_ses", "Ses kaydı boş", 400)
        if len(veri) > ayar["ses"]["en_buyuk_bayt"]:
            return hata("cok_buyuk", "Ses kaydı çok uzun", 400)
        if not durum["hazir"]:
            return hata("model_yok", "Ses sistemi hazırlanıyor; birkaç saniye sonra yeniden deneyin", 503)
        try:
            with kilit:
                s = parca["cevirici"].cevir(veri)
        except Exception:
            return hata("cevrilemedi", "Ses metne çevrilemedi; çağrı karşılayıcı elle yazacak", 500)
        with sayac_kilidi:
            sayac["n"] += 1
            cagri_id = f"C{sayac['n']:06d}"
        return {"durum": "alindi", "cagri_id": cagri_id, "metin": s["metin"], "guven": s["guven"],
                "ses_sn": s["ses_sn"], "isleme_ms": s["isleme_ms"], "cihaz": s["cihaz"], "konum": k}

    return uyg


def main() -> None:
    import uvicorn
    ap = argparse.ArgumentParser(description="VY servisi")
    ap.add_argument("--ag", action="store_true", help="aynı ağdaki telefonlara HTTPS ile aç")
    arg = ap.parse_args()
    ayar = ayar_yukle()
    s = ayar["servis"]
    if arg.ag:
        sert, anah = KOK / s["sertifika"], KOK / s["anahtar"]
        if not (sert.exists() and anah.exists()):
            raise SystemExit(f"Sertifika yok: {sert} ve {anah} gerekli (mkcert adımlarına bak).")
        uvicorn.run(olustur(ayar), host=s["ag_adresi"], port=s["kapi"], access_log=False,
                    ssl_certfile=str(sert), ssl_keyfile=str(anah))
    else:
        uvicorn.run(olustur(ayar), host=s["adres"], port=s["kapi"], access_log=False)
