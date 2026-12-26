using System.Globalization;
using System.Text.Json;
using Vy.Sunucu.Arayuz;
using Vy.Sunucu.Modeller;

namespace Vy.Sunucu.OrnekVeri;

/// <summary>
/// GEÇİCİ. Arka uç yazılana kadar ekranı besler; arka uç bağlanınca bu klasör silinir.
/// Hazır koleksiyonlar (List, Dictionary, LINQ) yalnızca burada kullanılır, projenin veri yapısı değildir.
/// Gerçek olmayanlar: tür ve birleştirme hazır dosyadan okunur (BOM çalışmaz), asılsızlık işareti hazırdır,
/// yollar ilk 100 çağrı için önceden hesaplanmıştır, ötekilerde düz çizgiyle tahmin edilir.
/// </summary>
public sealed class OrnekYonlendirme : IYonlendirme, IDisposable
{
    private sealed class Cagri
    {
        public int No, KelimePuani, OlayNo, Sinif;            // Sinif: örnek dosyadaki olay numarası, elle eklenende eksi
        public string Telefon = "", Metin = "";
        public string? Ifade, Tur, HazirTur;
        public int? AnlamPuani, OncekiOlay;
        public DateTimeOffset Zaman;
        public double? Enlem, Boylam;
        public bool Belirsiz, Asilsiz;
        public int Puan => Metin == "" ? 50 : Math.Max(KelimePuani, AnlamPuani ?? 0);
    }

    private sealed class Olay
    {
        public int No;
        public int? KatildigiOlay;
        public bool Kapali, Ayrildi;
        public List<Cagri> Cagrilar = [];
        public Cagri Ilk => Cagrilar[0];
        public string? Tur => Cagrilar.Select(c => c.Tur).FirstOrDefault(t => t != null);
        public bool Acik => !Kapali && KatildigiOlay == null;
    }

    private sealed class Birim
    {
        public int No;
        public string Ad = "", Istasyon = "";
        public BirimTuru Tur;
        public double X, Y;
        public BirimDurumu Durum;
        public int? OlayNo;
    }

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private const double BeklemeHizi = 0.05;
    private const int EkrandakiOlay = 20, BelirsizMetre = 500, EnUzunMetin = 2000;

    private static readonly Dictionary<string, int> Risk = new()
    {
        ["kalp_krizi"] = 95, ["nefes_darligi"] = 90, ["bilinc_kaybi"] = 90, ["trafik_kazasi"] = 85, ["sikismali_kaza"] = 95,
        ["yangin"] = 90, ["soba_zehirlenmesi"] = 90, ["silahli_saldiri"] = 95, ["kavga"] = 60, ["dusme_yaralanma"] = 50,
        ["dogum"] = 70, ["ilac_zehirlenmesi"] = 85, ["hipotermi"] = 75, ["cig"] = 95, ["hirsizlik"] = 45, ["kayip_kisi"] = 60,
        ["gurultu"] = 15, ["acil_degil"] = 0,
    };

    // Elle yazılan çağrıya tür veren küçük tablo; gerçekte bu cevap BOM'dan gelecek.
    private static readonly (string Parca, string Tur)[] TurIpuclari =
    [
        ("yangın", "yangin"), ("alev", "yangin"), ("duman", "yangin"), ("soba", "soba_zehirlenmesi"), ("sıkış", "sikismali_kaza"),
        ("kaza", "trafik_kazasi"), ("çarp", "trafik_kazasi"), ("bıçak", "silahli_saldiri"), ("silah", "silahli_saldiri"),
        ("nefes", "nefes_darligi"), ("boğul", "nefes_darligi"), ("kalp", "kalp_krizi"), ("göğ", "kalp_krizi"),
        ("bayıl", "bilinc_kaybi"), ("bilinc", "bilinc_kaybi"), ("doğum", "dogum"), ("ilaç", "ilac_zehirlenmesi"),
        ("düş", "dusme_yaralanma"), ("hırsız", "hirsizlik"), ("çal", "hirsizlik"), ("kavga", "kavga"), ("kayıp", "kayip_kisi"),
        ("gürültü", "gurultu"), ("müzik", "gurultu"), ("çığ", "cig"), ("don", "hipotermi"),
    ];

    private readonly Lock _kilit = new();
    private readonly JsonElement[] _ham;
    private readonly int[] _hazirOlay;
    private readonly string[] _hazirTur;
    private readonly HashSet<int> _asilsiz;
    private readonly Dictionary<int, Dictionary<int, (int Sure, string Yol)>> _rotalar = [];
    private readonly (string Ifade, int Agirlik)[] _ifadeler;
    private readonly Birim[] _birimler;
    private readonly List<Cagri> _cagrilar = [];
    private readonly List<Olay> _olaylar = [];
    private readonly Queue<Cagri> _bomKuyrugu = [];
    private readonly Timer _zamanlayici;
    private int _okunan, _vurus;
    private DateTimeOffset _saat = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(3));

    public event Action? Degisti;

    public OrnekYonlendirme(IWebHostEnvironment ortam)
    {
        var veri = VeriKlasoru(ortam.ContentRootPath);
        _ham = [.. Oku(Path.Combine(veri, "ham_cagrilar.json")).GetProperty("cagrilar").EnumerateArray()];
        _ifadeler = [.. Oku(Path.Combine(veri, "riskli_kelimeler.json")).GetProperty("ifadeler").EnumerateArray()
            .Select(e => (e.GetProperty("ifade").GetString()!, e.GetProperty("agirlik").GetInt32()))];

        var ornek = Oku(Path.Combine(AppContext.BaseDirectory, "OrnekVeri", "ornek.json"));
        _hazirOlay = [.. ornek.GetProperty("cagriOlay").EnumerateArray().Select(e => e.GetInt32())];
        _hazirTur = [.. ornek.GetProperty("cagriTur").EnumerateArray().Select(e => e.GetString()!)];
        _asilsiz = [.. ornek.GetProperty("asilsiz").EnumerateArray().Select(e => e.GetInt32())];
        _birimler = [.. ornek.GetProperty("birimler").EnumerateArray().Select(b => new Birim
        {
            No = b.GetProperty("no").GetInt32(), Ad = b.GetProperty("ad").GetString()!, Istasyon = b.GetProperty("istasyon").GetString()!,
            Tur = b.GetProperty("tur").GetString() switch { "ambulans" => BirimTuru.Ambulans, "polis" => BirimTuru.Polis, _ => BirimTuru.Itfaiye },
            X = b.GetProperty("x").GetDouble(), Y = b.GetProperty("y").GetDouble(),
        })];
        foreach (var olay in Oku(Path.Combine(AppContext.BaseDirectory, "OrnekVeri", "rotalar.json")).EnumerateObject())
            _rotalar[int.Parse(olay.Name)] = olay.Value.EnumerateObject()
                .ToDictionary(b => int.Parse(b.Name), b => (b.Value[0].GetInt32(), b.Value[1].GetString()!));

        _zamanlayici = new Timer(_ => Vurus(), null, 1000, 100);
    }

    public void Dispose() => _zamanlayici.Dispose();

    private static JsonElement Oku(string yol) => JsonDocument.Parse(File.ReadAllBytes(yol)).RootElement;

    private static string VeriKlasoru(string baslangic)
    {
        for (var k = new DirectoryInfo(baslangic); k != null; k = k.Parent)
            if (File.Exists(Path.Combine(k.FullName, "veri", "ham_cagrilar.json")))
                return Path.Combine(k.FullName, "veri");
        throw new DirectoryNotFoundException("veri/ham_cagrilar.json bulunamadı. Programı VY_calisma klasörünün içinden çalıştır.");
    }

    // Saniyede 10 kez: saat ilerler, BOM'un hızına yakın olarak (saniyede 20 çağrı) türler gelir.
    private void Vurus()
    {
        lock (_kilit)
        {
            if (_cagrilar.Count > 0) _saat = _saat.AddMilliseconds(100);
            for (var i = 0; i < 2 && _bomKuyrugu.TryDequeue(out var c); i++) TurGeldi(c);
            if (++_vurus % 10 != 0) return;
        }
        Degisti?.Invoke();
    }

    private void TurGeldi(Cagri c)
    {
        var olay = _olaylar[c.OlayNo - 1];
        c.Tur = c.HazirTur;
        c.AnlamPuani = Risk[c.Tur!];
        if (!olay.Acik || olay.Ayrildi || c.Tur == "acil_degil" || c.Enlem == null || c.Belirsiz) return;
        var ilk = _olaylar.Find(o => o.Acik && !o.Ayrildi && o != olay && o.Ilk.Sinif == c.Sinif && o.Tur == c.Tur);
        if (ilk != null) Kat(ilk, olay);
    }

    private Olay Kat(Olay a, Olay b)
    {
        var (kalan, giden) = a.Ilk.Zaman <= b.Ilk.Zaman ? (a, b) : (b, a);
        foreach (var c in giden.Cagrilar) { c.OncekiOlay = giden.No; c.OlayNo = kalan.No; }
        kalan.Cagrilar.AddRange(giden.Cagrilar);
        giden.Cagrilar = [];
        giden.KatildigiOlay = kalan.No;
        foreach (var u in _birimler.Where(u => u.OlayNo == giden.No)) u.OlayNo = kalan.No;
        return kalan;
    }

    private void Bildir() => Degisti?.Invoke();

    // ---------------------------------------------------------------- çağrı girişi
    public YuklemeSonucu Yukle(int adet)
    {
        int alinan = 0, son = Math.Min(_ham.Length, _okunan + adet), bas = _okunan;
        lock (_kilit)
        {
            for (; _okunan < son; _okunan++)
            {
                var h = _ham[_okunan];
                double? enlem = Sayi(h, "enlem"), boylam = Sayi(h, "boylam");
                var belirsiz = Sayi(h, "dogruluk_m") > BelirsizMetre;
                var metin = h.GetProperty("metin").GetString()?.Trim() ?? "";
                var zaman = h.GetProperty("zaman").GetDateTimeOffset();
                if (zaman > _saat) _saat = zaman;
                if (metin.Length > EnUzunMetin) continue;
                if (enlem != null && !belirsiz && !HaritaOlcu.AlanIcinde(enlem.Value, boylam!.Value)) continue;
                Kaydet(new Cagri
                {
                    Zaman = zaman, Telefon = h.GetProperty("telefon").GetString() ?? "", Metin = metin, Enlem = enlem, Boylam = boylam,
                    Belirsiz = belirsiz, Sinif = _hazirOlay[_okunan], HazirTur = _hazirTur[_okunan], Asilsiz = _asilsiz.Contains(_okunan + 1),
                });
                alinan++;
            }
        }
        Bildir();
        return new(son - bas, alinan, son - bas - alinan);
    }

    private static double? Sayi(JsonElement h, string ad) =>
        h.GetProperty(ad) is { ValueKind: JsonValueKind.Number } e ? e.GetDouble() : null;

    private Olay Kaydet(Cagri c)
    {
        c.No = _cagrilar.Count + 1;
        var kucuk = c.Metin.ToLower(Tr);
        foreach (var (ifade, agirlik) in _ifadeler)
            if (agirlik > c.KelimePuani && kucuk.Contains(ifade)) (c.KelimePuani, c.Ifade) = (agirlik, ifade);
        var olay = new Olay { No = _olaylar.Count + 1, Cagrilar = [c] };
        c.OlayNo = olay.No;
        _cagrilar.Add(c);
        _olaylar.Add(olay);
        if (c.Metin != "") _bomKuyrugu.Enqueue(c);
        return olay;
    }

    public (string? Hata, int OlayNo) Ekle(YeniCagri y)
    {
        var metin = y.Metin.Trim();
        if (metin == "") return ("Çağrı metni boş olamaz.", 0);
        if (metin.Length > EnUzunMetin) return ($"Metin en fazla 2.000 harf olabilir; şu an {metin.Length.ToString("N0", Tr)} harf.", 0);
        if ((y.Enlem == null) != (y.Boylam == null)) return ("Enlem ve boylamın ikisini de yaz ya da ikisini de boş bırak.", 0);
        if (y.Enlem != null && !HaritaOlcu.AlanIcinde(y.Enlem.Value, y.Boylam!.Value)) return ("Konum hizmet alanının dışında. Haritanın içinden bir nokta seç.", 0);
        var kucuk = metin.ToLower(Tr);
        int no;
        lock (_kilit)
        {
            no = Kaydet(new Cagri
            {
                Zaman = _saat, Telefon = y.Telefon.Trim(), Metin = metin, Enlem = y.Enlem, Boylam = y.Boylam, Sinif = -_cagrilar.Count - 1,
                HazirTur = TurIpuclari.FirstOrDefault(t => kucuk.Contains(t.Parca)).Tur ?? "acil_degil",
            }).No;
        }
        Bildir();
        return (null, no);
    }

    // ---------------------------------------------------------------- görünümler
    private int BeklemeDk(Olay o) => Math.Max(0, (int)(_saat - o.Ilk.Zaman).TotalMinutes);
    private static int Puan(Olay o) => o.Cagrilar.Max(c => c.Puan);
    private double Oncelik(Olay o) => Puan(o) + BeklemeHizi * BeklemeDk(o);

    private BirimTuru[] Gereken(Olay o) => OlayTurleri.Bul(o.Tur)?.Gereken ?? OlayTurleri.HepsiBirim;

    private BirimTuru[] Eksik(Olay o)
    {
        var atanan = _birimler.Where(u => u.OlayNo == o.No).Select(u => u.Tur).ToArray();
        if (o.Tur == null) return atanan.Length > 0 ? [] : OlayTurleri.HepsiBirim;   // tür bilinmiyorsa seçim yönlendiricinindir
        return [.. Gereken(o).Except(atanan)];
    }

    private bool Atandi(Olay o) => Eksik(o).Length == 0 && _birimler.Any(u => u.OlayNo == o.No);

    private OlayOzeti Ozet(Olay o)
    {
        var eksik = Eksik(o);
        var durum = o.Kapali ? OlayDurumu.Kapandi : Atandi(o) ? OlayDurumu.Yolda
            : o.Tur != null && eksik.Any(t => !_birimler.Any(u => u.Tur == t && u.Durum == BirimDurumu.Bosta)) ? OlayDurumu.BirimBekliyor
            : OlayDurumu.Bekliyor;
        return new(o.No, o.Tur, Puan(o), Oncelik(o), o.Cagrilar.Count, o.Ilk.Metin, BeklemeDk(o), o.Ilk.Enlem, o.Ilk.Boylam, o.Ilk.Belirsiz, durum, eksik);
    }

    private IEnumerable<Olay> Sirali(bool atanan) => _olaylar.Where(o => o.Acik && Atandi(o) == atanan)
        .OrderByDescending(Oncelik).ThenBy(o => o.Ilk.Zaman).ThenBy(o => o.No);

    public GenelDurum Durum()
    {
        lock (_kilit)
        {
            var atanan = _olaylar.Count(o => o.Acik && Atandi(o));
            return new(_saat, _olaylar.Count(o => o.Acik) - atanan, atanan, _bomKuyrugu.Count, _ham.Length - _okunan, true, true);
        }
    }

    public OlayOzeti[] Bekleyenler() { lock (_kilit) return [.. Sirali(false).Take(EkrandakiOlay).Select(Ozet)]; }
    public OlayOzeti[] Atananlar() { lock (_kilit) return [.. Sirali(true).Select(Ozet)]; }

    private static BirimGorunumu Gorunum(Birim u) =>
        new(u.No, u.Ad, u.Tur, u.Istasyon, HaritaOlcu.Enlem(u.Y), HaritaOlcu.Boylam(u.X), u.Durum, u.OlayNo);

    public BirimGorunumu[] Birimler() { lock (_kilit) return [.. _birimler.Select(Gorunum)]; }

    private Olay? AcikOlay(int no)
    {
        if (no < 1 || no > _olaylar.Count) return null;
        var o = _olaylar[no - 1];
        while (o.KatildigiOlay is { } k) o = _olaylar[k - 1];
        return o.Kapali ? null : o;
    }

    public OlayKartiBilgisi? Getir(int olayNo)
    {
        lock (_kilit)
        {
            if (AcikOlay(olayNo) is not { } o) return null;
            var enYuksek = o.Cagrilar.MaxBy(c => c.KelimePuani)!;
            var dk = BeklemeDk(o);
            var puan = new PuanDokumu(enYuksek.KelimePuani, enYuksek.Ifade, o.Cagrilar.Max(c => c.AnlamPuani),
                o.Cagrilar.All(c => c.Metin == ""), dk, BeklemeHizi * dk, Oncelik(o));
            var cagrilar = o.Cagrilar.OrderBy(c => c.Zaman).Select(c => new CagriGorunumu(c.No, c.Zaman, c.Telefon, c.Metin, c.OncekiOlay,
                c.Telefon == "" ? [] : [.. _cagrilar.Where(g => g.Telefon == c.Telefon && g.No < c.No)
                    .Select(g => new OncekiCagri(g.Zaman, g.OlayNo, _olaylar[g.OlayNo - 1].Kapali ? "" : g.Metin))])).ToArray();
            var oneriler = Eksik(o).Select(t => new OneriGrubu(t, [.. _birimler.Where(u => u.Tur == t && u.Durum == BirimDurumu.Bosta)
                .Select(u => new Oneri(Gorunum(u), Sure(o, u)?.Sure)).OrderBy(x => x.SureSn ?? int.MaxValue).Take(3)])).ToArray();
            return new(olayNo, Ozet(o), puan, o.Cagrilar.Any(c => c.Asilsiz), cagrilar,
                [.. _birimler.Where(u => u.OlayNo == o.No).Select(Gorunum)], oneriler);
        }
    }

    private (int Sure, string Yol, bool Tahmini)? Sure(Olay o, Birim u)
    {
        if (o.Ilk.Enlem == null) return null;
        if (_rotalar.TryGetValue(o.Ilk.Sinif, out var r) && r.TryGetValue(u.No, out var hazir)) return (hazir.Sure, hazir.Yol, false);
        double x = HaritaOlcu.X(o.Ilk.Boylam!.Value), y = HaritaOlcu.Y(o.Ilk.Enlem.Value);
        var metre = Math.Sqrt((x - u.X) * (x - u.X) + (y - u.Y) * (y - u.Y));
        return ((int)(metre * 1.4 / 11), FormattableString.Invariant($"M{u.X:0} {u.Y:0}L{x:0} {y:0}"), true);   // 40 km/sa
    }

    public RotaCizimi? Rota(int olayNo, int birimNo)
    {
        lock (_kilit)
            return AcikOlay(olayNo) is { } o && Sure(o, _birimler[birimNo - 1]) is { } s ? new(s.Yol, s.Sure, s.Tahmini) : null;
    }

    // ---------------------------------------------------------------- değişiklikler
    public string? Ata(int olayNo, int birimNo)
    {
        lock (_kilit)
        {
            var u = _birimler[birimNo - 1];
            if (AcikOlay(olayNo) is not { } o) return "Olay kapanmış; birim atanmadı.";
            if (u.Durum != BirimDurumu.Bosta) return $"{u.Ad} az önce başka bir olaya atandı. Öneriler yenilendi.";
            (u.Durum, u.OlayNo) = (BirimDurumu.Yolda, o.No);
        }
        Bildir();
        return null;
    }

    private static void Bosalt(Birim u) => (u.Durum, u.OlayNo) = (BirimDurumu.Bosta, null);

    public void GeriAl(int olayNo, int birimNo)
    {
        lock (_kilit)
            if (AcikOlay(olayNo) is { } o && _birimler[birimNo - 1] is var u && u.OlayNo == o.No) Bosalt(u);
        Bildir();
    }

    public void OlayYerinde(int birimNo)
    {
        lock (_kilit)
            if (_birimler[birimNo - 1] is { Durum: BirimDurumu.Yolda } u) u.Durum = BirimDurumu.OlayYerinde;
        Bildir();
    }

    public void Kapat(int olayNo)
    {
        lock (_kilit)
        {
            if (AcikOlay(olayNo) is not { } o) return;
            o.Kapali = true;
            foreach (var c in o.Cagrilar) c.Metin = c.Metin == "" ? "" : "silindi";
            foreach (var u in _birimler.Where(u => u.OlayNo == o.No)) Bosalt(u);
        }
        Bildir();
    }

    public void Ayir(int cagriNo)
    {
        lock (_kilit)
        {
            var c = _cagrilar[cagriNo - 1];
            if (c.OncekiOlay is not { } eski || AcikOlay(c.OlayNo) is not { } simdiki) return;
            var donen = _olaylar[eski - 1];
            donen.Cagrilar = [.. simdiki.Cagrilar.Where(g => g.OncekiOlay == eski)];
            simdiki.Cagrilar = [.. simdiki.Cagrilar.Except(donen.Cagrilar)];
            foreach (var g in donen.Cagrilar) (g.OlayNo, g.OncekiOlay) = (eski, null);
            (donen.KatildigiOlay, donen.Ayrildi) = (null, true);
        }
        Bildir();
    }

    public int Birlestir(int olayNo, int digerOlayNo)
    {
        int kalan;
        lock (_kilit)
        {
            if (AcikOlay(olayNo) is not { } a || AcikOlay(digerOlayNo) is not { } b || a == b) return olayNo;
            kalan = Kat(a, b).No;
        }
        Bildir();
        return kalan;
    }

    public OlayOzeti[] BirlestirmeAdaylari(int olayNo)
    {
        lock (_kilit)
        {
            if (AcikOlay(olayNo) is not { } o) return [];
            return [.. _olaylar.Where(d => d.Acik && d != o).OrderByDescending(d => d.Tur != null && d.Tur == o.Tur)
                .ThenBy(d => Uzaklik(o.Ilk, d.Ilk) ?? double.MaxValue).Take(8).Select(Ozet)];
        }
    }

    private static double? Uzaklik(Cagri a, Cagri b) => a.Enlem == null || b.Enlem == null ? null
        : Math.Sqrt(Math.Pow(HaritaOlcu.X(a.Boylam!.Value) - HaritaOlcu.X(b.Boylam!.Value), 2)
                  + Math.Pow(HaritaOlcu.Y(a.Enlem.Value) - HaritaOlcu.Y(b.Enlem.Value), 2));
}
