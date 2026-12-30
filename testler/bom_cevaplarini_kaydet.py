"""Açık BOM servisine 10.000 ham çağrıyı sorar, cevapları testler/bom_cevaplari.json dosyasına yazar.

KULLANIM:  1) BOM servisini aç (uv run bom-calisma)   2) python testler/bom_cevaplarini_kaydet.py
Bütün sistem testleri bu kaydı kullanır; böylece BOM açık olmadan da gerçek BOM cevaplarıyla sınanır. Dosyada metin yoktur.
"""
import json, time, urllib.request
from pathlib import Path

KOK = Path(__file__).resolve().parent.parent
ac = urllib.request.build_opener(urllib.request.ProxyHandler({})).open


def main():
    cagrilar = json.loads((KOK / "veri/ham_cagrilar.json").read_text(encoding="utf-8"))["cagrilar"]
    turler, puanlar, cevrim, bas = [], {}, 0, time.time()
    for c in cagrilar:
        if not c["metin"].strip():
            turler.append(None)
            continue
        istek = urllib.request.Request("http://127.0.0.1:8100/siniflandir", json.dumps({"cagri_id": str(c["sira"]), "metin": c["metin"].strip()}).encode(),
                                       {"Content-Type": "application/json"})
        cevap = json.load(ac(istek, timeout=10))
        assert cevap["durum"] == "tamam" and cevap["hesaplayan"] == "simulator", cevap["durum"]
        turler.append(cevap["olay_turu"])
        puanlar[cevap["olay_turu"]] = cevap["anlam_puani"]
        cevrim += cevap["cevrim_sayisi"]
    sorulan = sum(t is not None for t in turler)
    (KOK / "testler/bom_cevaplari.json").write_text(json.dumps(
        {"aciklama": "Gerçek BOM servisinin (nöronlu program) ham_cagrilar.json için verdiği türler; sıra aynıdır, metni boş çağrıda null.",
         "toplam_cevrim": cevrim, "puanlar": puanlar, "turler": turler}, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"{sorulan} çağrı, {time.time() - bas:.0f} sn, ortalama {cevrim / sorulan:.0f} çevrim")


main()
