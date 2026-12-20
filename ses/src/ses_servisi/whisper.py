"""Ses → metin: faster-whisper (large-v3-turbo, int8) ekran kartında.

Akıştaki yeri:  C# VY servisi ── ses (webm/mp4) ──► POST /cevir ──► [SesCevirici.cevir] ──► metin ──► çağrı kaydı

  - Ses diske yazılmaz: bellekten (BytesIO) okunur, iş bitince bırakılır.
  - Ekran kartı (CUDA) kullanılamazsa işlemciye (int8) düşer; hangi cihazın çalıştığı cevapta yazar.
  - Windows'ta CUDA kütüphaneleri pip paketleriyle gelir (nvidia-cublas-cu12, nvidia-cudnn-cu12);
    ctranslate2'nin onları bulabilmesi için klasörleri DLL arama yoluna ekleriz.
"""

import io
import math
import os
import sys
import time
from pathlib import Path


# NE İŞE YARAR: pip ile kurulan nvidia-* paketlerinin bin/ klasörlerini DLL arama yoluna ekler.
# KULLANAN: SesCevirici (model yüklenmeden önce). Windows dışında bir şey yapmaz.
def cuda_kutuphanelerini_bul() -> list:
    if sys.platform != "win32":
        return []
    eklenen = []
    for yol in sys.path:
        nv = Path(yol) / "nvidia"
        if not nv.is_dir():
            continue
        for bin_klasoru in nv.glob("*/bin"):
            os.add_dll_directory(str(bin_klasoru))
            os.environ["PATH"] = str(bin_klasoru) + os.pathsep + os.environ.get("PATH", "")
            eklenen.append(bin_klasoru.parent.name)
    return eklenen


# NE İŞE YARAR: Kayıt dosyasını (webm, mp4, m4a, wav…) Whisper'ın istediği hâle getirir:
#   16 kHz, tek kanal, -1..1 arası ondalık sayılar. Bellekte çalışır, diske yazmaz.
# Neden kendimiz: faster-whisper'ın kendi çözücüsü PyAV'ın yeni sürümlerinde kaldırılan bir
#   parametreyi (metadata_errors) kullanıyor ve hata veriyor; burada yalnızca kalıcı API'yi kullanıyoruz.
def sesi_coz(ses: bytes, hiz: int = 16000):
    import av
    import numpy as np
    parcalar = []
    with av.open(io.BytesIO(ses), mode="r") as kap:
        akis = next(s for s in kap.streams if s.type == "audio")
        donusturucu = av.AudioResampler(format="s16", layout="mono", rate=hiz)
        for cerceve in kap.decode(akis):
            for c in donusturucu.resample(cerceve):
                parcalar.append(c.to_ndarray().reshape(-1))
        for c in donusturucu.resample(None):           # içeride kalan son örnekler
            parcalar.append(c.to_ndarray().reshape(-1))
    if not parcalar:
        return np.zeros(0, dtype=np.float32)
    return (np.concatenate(parcalar).astype(np.float32) / 32768.0)


class SesCevirici:
    # NE İŞE YARAR: Modeli bir kez yükler (~10-30 sn, ilk seferde indirir). Önce ekran kartı denenir.
    def __init__(self, ayar: dict):
        a = ayar["ses"]
        self.ayar = a
        cuda_kutuphanelerini_bul()
        from faster_whisper import WhisperModel           # ağır kütüphane: yalnızca burada
        self.cihaz = a["cihaz"]
        try:
            self.model = WhisperModel(a["model"], device=a["cihaz"], compute_type=a["hesaplama"])
            self._isit()
        except Exception as e:                            # CUDA yok / kütüphane eksik
            self.cuda_hatasi = f"{type(e).__name__}: {e}"
            self.cihaz = "cpu"
            self.model = WhisperModel(a["model"], device="cpu", compute_type=a["cpu_hesaplama"])
            self._isit()
        else:
            self.cuda_hatasi = None

    # İlk çeviri yavaştır (çekirdekler derlenir); açılışta bir kez kısa bir sessizlik çevrilir.
    def _isit(self) -> None:
        import numpy as np
        list(self.model.transcribe(np.zeros(16000, dtype=np.float32), language=self.ayar["dil"])[0])

    # NE İŞE YARAR: Ses baytlarını metne çevirir.
    #   baglam=True: ayarlar/vy.json → ses.baglam cümlesi Whisper'a verilir (112 kelimeleri beklensin).
    #   Dönen: {"metin", "ses_sn", "isleme_ms", "guven", "cihaz"}
    #   guven: parçaların ortalama log-olasılığının üssü (0..1); düşükse metin şüphelidir.
    def cevir(self, ses: bytes, baglam: bool = True) -> dict:
        t0 = time.perf_counter()
        parcalar, bilgi = self.model.transcribe(sesi_coz(ses), language=self.ayar["dil"],
                                                beam_size=self.ayar["isin_genisligi"], vad_filter=True,
                                                initial_prompt=self.ayar.get("baglam") if baglam else None)
        parcalar = list(parcalar)                          # üreteç: asıl çeviri burada yapılır
        metin = " ".join(p.text.strip() for p in parcalar).strip()
        guven = math.exp(sum(p.avg_logprob for p in parcalar) / len(parcalar)) if parcalar else 0.0
        return {"metin": metin, "ses_sn": round(bilgi.duration, 2),
                "isleme_ms": round(1000 * (time.perf_counter() - t0)), "guven": round(guven, 3),
                "cihaz": self.cihaz}
