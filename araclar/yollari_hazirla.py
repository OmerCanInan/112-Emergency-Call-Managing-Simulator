"""Yol ağını hazırlar: OpenStreetMap'ten indirilen ham dosya -> veri/yollar.json (yol hesabı) ve wwwroot/harita/yollar.json (çizim).

KULLANIM (yalnızca yol verisi yenilenince):  python araclar/yollari_hazirla.py erzurum_yollar.json
Ham dosya Overpass'tan iner (enlem 39,84-39,97; boylam 41,08-41,40; bütün "highway" yolları) ve büyük olduğu için depoda durmaz.
Yolun süresi = uzunluk / yol türünün varsayılan hızı. Ana ağa bağlı olmayan küçük parçalar atılır.
"""
import collections, json, math, sys
from pathlib import Path

KOK = Path(__file__).resolve().parent.parent
GUNEY, BATI, KUZEY, DOGU = 39.84, 41.08, 39.97, 41.40
MX, MY = 111320 * math.cos(math.radians((GUNEY + KUZEY) / 2)), 110950
HIZ = {"trunk": 80, "trunk_link": 50, "primary": 60, "primary_link": 45, "secondary": 50, "secondary_link": 40, "tertiary": 45,
       "tertiary_link": 35, "unclassified": 40, "residential": 30, "living_street": 15, "service": 20}      # km/sa, varsayım
KATMAN = {"trunk": "a", "trunk_link": "a", "primary": "a", "primary_link": "a", "secondary": "b", "secondary_link": "b",
          "tertiary": "c", "tertiary_link": "c", "service": "e"}


def metre(enlem, boylam):
    return (boylam - BATI) * MX, (KUZEY - enlem) * MY


def sadelestir(p, pay):
    """Douglas-Peucker: çizgiyi en çok pay metre kaydırarak daha az noktayla çizer."""
    if len(p) < 3:
        return p
    (x1, y1), (x2, y2) = p[0], p[-1]
    boy, en, k = math.hypot(x2 - x1, y2 - y1), 0, 0
    for i in range(1, len(p) - 1):
        x, y = p[i]
        d = abs((x2 - x1) * (y1 - y) - (x1 - x) * (y2 - y1)) / boy if boy else math.hypot(x - x1, y - y1)
        if d > en:
            en, k = d, i
    return sadelestir(p[:k + 1], pay)[:-1] + sadelestir(p[k:], pay) if en > pay else [p[0], p[-1]]


def svg(p):
    p = [(round(x), round(y)) for x, y in p]
    return f"M{p[0][0]} {p[0][1]}l" + " ".join(f"{b[0] - a[0]} {b[1] - a[1]}" for a, b in zip(p, p[1:]))


def main():
    ham = json.load(open(sys.argv[1], encoding="utf-8"))["elements"]
    nokta = {x["id"]: (x["lat"], x["lon"]) for x in ham if x["type"] == "node"}
    cizim, yollar, komsu = collections.defaultdict(str), [], collections.defaultdict(list)
    for w in (x for x in ham if x["type"] == "way"):
        n, tur = [i for i in w["nodes"] if i in nokta], w["tags"]["highway"]
        if len(n) < 2:
            continue
        cizim[KATMAN.get(tur, "d")] += svg(sadelestir([metre(*nokta[i]) for i in n], 3))
        tek = w["tags"].get("oneway") in ("yes", "true", "1") or w["tags"].get("junction") == "roundabout"
        ters = w["tags"].get("oneway") == "-1"
        for a, b in zip(n, n[1:]):
            sn = math.dist(metre(*nokta[a]), metre(*nokta[b])) / (HIZ.get(tur, 30) / 3.6)
            yollar.append((b, a, sn, 1) if ters else (a, b, sn, int(tek)))
            komsu[a].append(b)
            komsu[b].append(a)
    gorulen, ana = set(), []
    for s in komsu:                                                       # en büyük bağlı parça
        if s in gorulen:
            continue
        gorulen.add(s)
        parca = [s]
        for k in parca:
            for q in komsu[k]:
                if q not in gorulen:
                    gorulen.add(q)
                    parca.append(q)
        ana = max(ana, parca, key=len)
    no = {k: i for i, k in enumerate(sorted(ana))}
    ag = {"surum": 1, "kaynak": "© OpenStreetMap katkıcıları, ODbL 1.0", "kavsaklar": [list(nokta[k]) for k in no],
          "yollar": [[no[a], no[b], round(sn, 2), t] for a, b, sn, t in yollar if a in no and a != b]}
    (KOK / "veri" / "yollar.json").write_text(json.dumps(ag, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    g, y = metre(GUNEY, DOGU)
    (KOK / "kaynak/Vy.Sunucu/wwwroot/harita/yollar.json").write_text(
        json.dumps({"en": round(g), "boy": round(y), **cizim}, separators=(",", ":")), encoding="utf-8")
    print(f"{len(no)} kavşak (toplam {len(komsu)}), {len(ag['yollar'])} yol")


main()
