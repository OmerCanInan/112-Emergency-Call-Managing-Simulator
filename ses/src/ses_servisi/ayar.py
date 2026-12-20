"""Ortak ayarlar. Depo kökündeki ayarlar/vy.json okunur (C# servisiyle aynı dosya)."""

import json
from pathlib import Path

KOK = Path(__file__).resolve().parents[3]          # ses/src/ses_servisi/ayar.py → depo kökü
AYAR_DOSYASI = KOK / "ayarlar" / "vy.json"


# NE İŞE YARAR: ayarlar/vy.json'ı okur.  KULLANAN: servis, testler, ölçüm.
def ayar_yukle(dosya: Path = AYAR_DOSYASI) -> dict:
    return json.loads(dosya.read_text(encoding="utf-8"))
