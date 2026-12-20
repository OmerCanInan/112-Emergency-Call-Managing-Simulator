"""Arayanın konumu: hizmet alanında mı, ne kadar güvenilir?

Kurallar (20 Ara kararları):
  - Hizmet alanı dışındaki çağrı ELENİR; arayana mesaj gösterilir.
  - Konum izni yoksa ya da konum alınamadıysa çağrı ELENMEZ; "konum bilinmiyor" diye alınır
    (gerçek 112'de de konumsuz çağrı reddedilmez, çağrı alıcı adresi sorar).
  - GPS doğruluğu eşikten kötüyse (varsayılan ±500 m) çağrı alınır, "konum belirsiz" işareti konur.
"""


# NE İŞE YARAR: Konumu değerlendirir.  O(1)
#   lat, lon: derece (None = konum yok); dogruluk_m: tarayıcının bildirdiği yarıçap (None = bilinmiyor)
#   Dönen: {"durum": "icerde" | "disarida" | "yok", "belirsiz": bool, "dogruluk_m", "mesaj"}
def konum_degerlendir(lat, lon, dogruluk_m, ayar: dict) -> dict:
    k = ayar["konum"]
    if lat is None or lon is None:
        return {"durum": "yok", "belirsiz": True, "dogruluk_m": None, "mesaj": k["konumsuz_mesaji"]}
    try:
        lat, lon = float(lat), float(lon)
        dogruluk = None if dogruluk_m is None else float(dogruluk_m)
    except (TypeError, ValueError):
        return {"durum": "yok", "belirsiz": True, "dogruluk_m": None, "mesaj": k["konumsuz_mesaji"]}
    if not (-90 <= lat <= 90 and -180 <= lon <= 180):
        return {"durum": "yok", "belirsiz": True, "dogruluk_m": None, "mesaj": k["konumsuz_mesaji"]}
    s = k["sinir_kutusu"]
    if not (s["guney"] <= lat <= s["kuzey"] and s["bati"] <= lon <= s["dogu"]):
        return {"durum": "disarida", "belirsiz": False, "dogruluk_m": dogruluk, "mesaj": k["disarida_mesaji"]}
    belirsiz = dogruluk is None or dogruluk > k["belirsiz_esik_m"]
    mesaj = f"Konum belirsiz (±{dogruluk:.0f} m)" if belirsiz and dogruluk is not None else \
        "Konum doğruluğu bilinmiyor" if belirsiz else f"Konum alındı (±{dogruluk:.0f} m)"
    return {"durum": "icerde", "belirsiz": belirsiz, "dogruluk_m": dogruluk, "mesaj": mesaj}
