"""Asılsızlık modelini eğitir: 3, 4 ve 5 harflik parçalar + lojistik regresyon -> veri/asilsizlik_modeli.json

KULLANIM:  python asilsizlik/egit.py          (yalnızca numpy ister; sonuç dosyası depoda hazırdır)

Eğitim verisi: 10.000 kurgusal çağrının ilk 6.000'i ve cevap anahtarındaki "asilsiz" alanı.
  1-4.000 ağırlıkları öğretir; 4.001-6.000 eşiği seçer: gerçek çağrıların en fazla %5'i işaretlensin.
  Son 4.000 çağrı burada hiç okunmaz; testler/ onlarla, üstelik ilk 6.000'de geçmeyen metinlerle sınar.
Metni sadeleştirme adımları PuanlamaServisi.Sadelestir ile aynıdır.
"""
import collections, json, re
from pathlib import Path

import numpy as np

KOK = Path(__file__).resolve().parent.parent
EGITIM, ESIK = 4000, 6000
EN_AZ_GECIS, OGRENME, TUR, L2 = 5, 2.0, 500, 0.002
EN_COK_YANLIS = 0.05
HARF = str.maketrans("çğıöşüâîû", "cgiosuaiu")


def sadelestir(metin):
    metin = metin.replace("İ", "i").replace("I", "ı").lower().translate(HARF)
    return re.sub("[^a-z0-9]+", " ", metin).strip()


def parcalar(metin):
    s = f" {sadelestir(metin)} "
    return [s[i:i + n] for n in (3, 4, 5) for i in range(len(s) - n + 1)]


def main():
    ham = json.loads((KOK / "veri/ham_cagrilar.json").read_text(encoding="utf-8"))["cagrilar"][:ESIK]
    cevap = json.loads((KOK / "veri/cevap_anahtari.json").read_text(encoding="utf-8"))["cevaplar"][:ESIK]
    kume = [(parcalar(c["metin"]), a["asilsiz"], i < EGITIM) for i, (c, a) in enumerate(zip(ham, cevap)) if c["metin"].strip()]
    sayim = collections.Counter(p for k, _, e in kume if e for p in set(k))
    sozluk = {p: i for i, p in enumerate(sorted(p for p, n in sayim.items() if n >= EN_AZ_GECIS))}
    X = np.zeros((len(kume), len(sozluk)), np.float32)
    for i, (k, _, _) in enumerate(kume):
        for p in k:
            if p in sozluk:
                X[i, sozluk[p]] += 1
        X[i] /= np.sqrt(max(len(k), 1))                                   # uzun metin fazla ağır basmasın
    y, egitim = np.array([a for _, a, _ in kume], np.float32), np.array([e for _, _, e in kume])

    A, b, w, s = X[egitim], y[egitim], np.zeros(len(sozluk), np.float32), 0.0
    denge = np.where(b == 1, len(b) / 2 / b.sum(), len(b) / 2 / (1 - b).sum())
    for _ in range(TUR):                                                  # gradyan inişi
        fark = (1 / (1 + np.exp(-(A @ w + s))) - b) * denge / len(b)
        w -= OGRENME * (A.T @ fark + L2 * w)
        s -= OGRENME * fark.sum()

    olasilik = 1 / (1 + np.exp(-(X @ w + s)))
    ayri, gercek = ~egitim, y == 0
    aday = np.sort(olasilik[ayri & gercek])
    esik = float(aday[int(np.ceil(len(aday) * (1 - EN_COK_YANLIS))) - 1]) + 1e-4
    print(f"{len(sozluk)} parça, eşik {esik:.4f}")
    print(f"eşik bölümünde: gerçek çağrının %{100 * (olasilik[ayri & gercek] >= esik).mean():.1f}'i, asılsızın %{100 * (olasilik[ayri & ~gercek] >= esik).mean():.1f}'i")
    model = {"surum": 1, "egitim": f"veri/ham_cagrilar.json, ilk {EGITIM} çağrı; eşik sonraki {ESIK - EGITIM} çağrıdan", "sapma": round(float(s), 5), "esik": round(esik, 4),
             "agirliklar": {p: round(float(w[i]), 4) for p, i in sozluk.items() if abs(w[i]) >= 0.02}}
    (KOK / "veri/asilsizlik_modeli.json").write_text(json.dumps(model, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")


if __name__ == "__main__":
    main()
