"""Ses servisi: POST /cevir (ses → metin), GET /saglik.

Çalıştırma (ses/ klasöründe):  uv run python -m ses_servisi       → http://127.0.0.1:8300
Yalnızca bu bilgisayardan erişilir; telefonlar C# VY servisine bağlanır, o da sesi buraya iletir.

Gizlilik: ses diske yazılmaz, erişim kaydı kapalı, hata mesajlarında metin yok.
"""

import threading
from contextlib import asynccontextmanager
from typing import Callable

from fastapi import FastAPI, File, UploadFile
from fastapi.responses import JSONResponse

from .ayar import ayar_yukle


def hata(kod: str, mesaj: str, http: int) -> JSONResponse:
    return JSONResponse({"durum": "hata", "hata": {"kod": kod, "mesaj": mesaj}}, status_code=http)


# NE İŞE YARAR: Servisi kurar. cevirici verilirse (testler) model yüklenmez;
#   yukleyici: gerçek çalıştırmada SesCevirici'yi kuran fonksiyon (arka planda çalışır).
def olustur(ayar: dict = None, cevirici=None, yukleyici: Callable = None) -> FastAPI:
    ayar = ayar or ayar_yukle()
    durum = {"hazir": cevirici is not None, "sorun": None}
    parca = {"cevirici": cevirici}
    kilit = threading.Lock()                      # ekran kartında aynı anda tek çeviri

    def yukle():
        try:
            if yukleyici is None:
                from .whisper import SesCevirici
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

    uyg = FastAPI(title="Ses servisi", docs_url=None, redoc_url=None, lifespan=yasam)

    @uyg.get("/saglik")
    def saglik():
        if durum["hazir"]:
            return {"durum": "hazir", "cihaz": getattr(parca["cevirici"], "cihaz", None)}
        return {"durum": "model_yok" if durum["sorun"] else "yukleniyor", "cihaz": None}

    # NE İŞE YARAR: Ses baytlarını metne çevirir → {"metin", "ses_sn", "isleme_ms", "guven", "cihaz"}
    @uyg.post("/cevir")
    def cevir(ses: UploadFile = File(...)):
        veri = ses.file.read(ayar["ses"]["en_buyuk_bayt"] + 1)
        if not veri:
            return hata("bos_ses", "Ses kaydı boş", 400)
        if len(veri) > ayar["ses"]["en_buyuk_bayt"]:
            return hata("cok_buyuk", "Ses kaydı çok uzun", 400)
        if not durum["hazir"]:
            return hata("model_yok", "Ses sistemi hazırlanıyor; birkaç saniye sonra yeniden deneyin", 503)
        try:
            with kilit:
                return parca["cevirici"].cevir(veri)
        except Exception:
            return hata("cevrilemedi", "Ses metne çevrilemedi; çağrı karşılayıcı elle yazacak", 500)

    return uyg


def main() -> None:
    import uvicorn
    ayar = ayar_yukle()
    uvicorn.run(olustur(ayar), host=ayar["ses"]["adres"], port=ayar["ses"]["kapi"], access_log=False)
