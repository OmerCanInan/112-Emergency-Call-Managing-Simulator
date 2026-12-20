"""Whisper ölçümü: model ekran kartında mı çalışıyor, ne kadar hızlı?

Çalıştırma:
  uv run python tests/whisper_olcum.py                    ← yalnızca yükleme + ekran kartı kontrolü
  uv run python tests/whisper_olcum.py ses1.m4a ses2.webm ← dosyaları çevirir, süreleri yazar
  ... --cpu                                                ← karşılaştırma için işlemcide de çevirir
  ... --baglamsiz                                          ← her dosyayı bağlam cümlesiyle ve onsuz çevirir
  uv run python tests/whisper_olcum.py tests/ses_ornekleri/*.webm --baglamsiz   ← hazır örnekler (ses/ klasöründe)

Hedef: 20 sn'lik çağrı ekran kartında ≤ 3 sn.
Ses dosyası kaydetmek için: telefonun ses kaydedicisi ya da arayan sayfası (sonuç kartında süre yazar).
"""

import argparse
import copy
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))

from ses_servisi.ayar import ayar_yukle  # noqa: E402
from ses_servisi.whisper import SesCevirici, cuda_kutuphanelerini_bul  # noqa: E402

ap = argparse.ArgumentParser()
ap.add_argument("dosyalar", nargs="*")
ap.add_argument("--cpu", action="store_true")
ap.add_argument("--baglamsiz", action="store_true", help="bağlamlı ve bağlamsız çeviriyi karşılaştır")
arg = ap.parse_args()
# Windows PowerShell '*' karakterini açmaz: kalıpları kendimiz açıyoruz.
arg.dosyalar = [str(p) for d in arg.dosyalar for p in (sorted(Path().glob(d)) if any(c in d for c in "*?") else [Path(d)])]
eksik = [d for d in arg.dosyalar if not Path(d).is_file()]
if eksik:
    sys.exit(f"Dosya bulunamadı: {', '.join(eksik)}  (C:\\VY_calisma içinde olmalı ya da tam yolunu yaz)")

print(f"CUDA kütüphaneleri (pip): {', '.join(cuda_kutuphanelerini_bul()) or 'bulunamadı'}")
ayar = ayar_yukle()
denenecek = [("ekran kartı", ayar)]
if arg.cpu:
    a2 = copy.deepcopy(ayar)
    a2["ses"]["cihaz"] = "cpu"
    a2["ses"]["hesaplama"] = a2["ses"]["cpu_hesaplama"]
    denenecek.append(("işlemci", a2))

for ad, a in denenecek:
    t0 = time.perf_counter()
    c = SesCevirici(a)
    print(f"\n[{ad}] model yüklendi: {time.perf_counter() - t0:.1f} sn · çalışan cihaz: {c.cihaz}")
    if c.cuda_hatasi:
        print(f"  ekran kartı kullanılamadı → işlemciye düştü: {c.cuda_hatasi}")
    for d in arg.dosyalar:
        veri = Path(d).read_bytes()
        for baglam in ((True, False) if arg.baglamsiz else (True,)):
            s = c.cevir(veri, baglam=baglam)
            hiz = s["ses_sn"] / (s["isleme_ms"] / 1000) if s["isleme_ms"] else 0
            etiket = ("bağlamlı " if baglam else "bağlamsız") if arg.baglamsiz else ""
            print(f"  {Path(d).name} {etiket}: {s['ses_sn']} sn ses → {s['isleme_ms']} ms ({hiz:.1f}× gerçek zaman) · "
                  f"güven {s['guven']}\n    «{s['metin']}»")
