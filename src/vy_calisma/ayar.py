"""Ayarlar ve proje kökü. Bütün sabitler ayarlar/vy.json'dan okunur."""

import json
from pathlib import Path

KOK = Path(__file__).resolve().parents[2]
AYAR_DOSYASI = KOK / "ayarlar" / "vy.json"


# NE İŞE YARAR: ayarlar/vy.json'ı okur.  KULLANAN: servis, ses, konum, testler.
def ayar_yukle(dosya: Path = AYAR_DOSYASI) -> dict:
    return json.loads(dosya.read_text(encoding="utf-8"))
