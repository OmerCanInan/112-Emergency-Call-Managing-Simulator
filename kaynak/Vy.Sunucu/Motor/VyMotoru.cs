using Vy.Sunucu.Arayuz;
using Vy.Sunucu.Modeller;
using Vy.Sunucu.Servisler;
using Vy.Yapilar;

namespace Vy.Sunucu.Motor;

/// <summary>
/// NE İŞE YARAR: Bütün servisleri kurar ve ekranla aralarında durur. Veriyi değiştiren her işlem buradaki tek kilidin içinde yapılır;
/// böylece kayıt tablosu, sıra, ızgara ve arayan geçmişi hep birlikte değişir. BOM isteği, yol hesabı ve diske yazma kilidin dışındadır.
/// </summary>
public sealed class VyMotoru : IYonlendirme, IAsyncDisposable
{
    private const int EnCokBomDenemesi = 3, YuklemeParcasi = 200, DenetimAraligiSn = 30;

    private sealed record BirimKaydi(int No, string Ad, BirimTuru Tur, string Istasyon, double Enlem, double Boylam);
    private sealed record BirimDosyasi(BirimKaydi[] Birimler);

    private readonly Lock _kilit = new();
    private readonly Depo _depo;
    private readonly PuanlamaServisi _puanlama;
    private readonly AsilsizlikServisi _asilsizlik;
    private readonly RotaServisi _rota;
    private readonly CagriGirisServisi _giris;
    private readonly ArayanServisi _arayan = new();
    private readonly SiralamaServisi _siralama;
    private readonly BirlestirmeServisi _birlestirme;
    private readonly AtamaServisi _atama;
    private readonly OlayServisi _olay;
    private readonly BirimOneriServisi _oneri;
    private readonly BomIstemcisi _bom;
    private readonly YedekServisi _yedek;
    private readonly IslemKaydiServisi _kayit;
    private readonly CiftBagliListe<Cagri> _bomKuyrugu = new();    // geliş sırasıyla tür bekleyen çağrılar
    private readonly CancellationTokenSource _dur = new();
    private readonly SemaphoreSlim _yedekSirasi = new(1);
    private Task _bomIsi = Task.CompletedTask, _saniyeIsi = Task.CompletedTask;
    private int _okunan;
    private bool _bomAcik, _yedekGerek;
    private string? _uyari;

    public event Action? Degisti;

    public VyMotoru(Klasorler klasor, HttpMessageHandler? bomIsleyici = null)
    {
        string Veri(string ad) => Path.Combine(klasor.Veri, ad);
        var ayar = Json.Oku<Ayarlar>(Veri("ayarlar.json"));
        OlayTurleri.Yukle(ayar.Turler);
        _depo = new(ayar);
        _puanlama = new(Veri("riskli_kelimeler.json"));
        _asilsizlik = new(Veri("asilsizlik_modeli.json"));
        _rota = new(Veri("yollar.json"), ayar.RotaOnbellegi);
        _giris = new(Veri("ham_cagrilar.json"), ayar, _puanlama, _asilsizlik, _rota);
        _siralama = new(_depo);
        _birlestirme = new(_depo, _siralama);
        _atama = new(_depo, _siralama);
        _olay = new(_depo, _siralama, _birlestirme, _arayan, _atama);
        _oneri = new(_rota);
        _bom = new(ayar, bomIsleyici);
        _yedek = new(klasor.Calisma);
        _kayit = new(klasor.Calisma);
        foreach (var b in Json.Oku<BirimDosyasi>(Veri("birimler.json")).Birimler)
            _depo.Birimler.Ekle(new() { No = b.No, Ad = b.Ad, Tur = b.Tur, Istasyon = b.Istasyon, Enlem = b.Enlem, Boylam = b.Boylam, Kavsak = _rota.EnYakinKavsak(b.Enlem, b.Boylam) });
        YedegiYukle();
    }

    // Testlerin ve ölçümlerin baktığı parçalar.
    public Depo Depo => _depo;
    public SiralamaServisi Siralama => _siralama;
    public BirlestirmeServisi Birlestirme => _birlestirme;
    public RotaServisi RotaHesabi => _rota;
    public PuanlamaServisi Puanlama => _puanlama;
    public AsilsizlikServisi Asilsizlik => _asilsizlik;

    /// <summary>BOM kuyruğunu ve saniyelik işi başlatır.</summary>
    public void Baslat()
    {
        _bomIsi = Task.Run(BomDongusu);
        _saniyeIsi = Task.Run(SaniyelikIs);
    }

    public async ValueTask DisposeAsync()
    {
        if (_dur.IsCancellationRequested) return;
        _dur.Cancel();
        await Task.WhenAll(_bomIsi, _saniyeIsi).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        YedegiYaz();
        _bom.Dispose();
        _kayit.Dispose();
    }

    private void Bitti() { _yedekGerek = true; }

    // ---------------------------------------------------------------- çağrı girişi
    private Olay Kaydet(Cagri c)
    {
        c.No = _depo.Cagrilar.Ekle(c);
        var o = new Olay { Ilk = c };
        o.No = _depo.Olaylar.Ekle(o);
        c.OlayNo = o.No;
        c.Dugum = o.Cagrilar.SonaEkle(c);
        _depo.Saat.Ilerlet(c.Zaman);
        _arayan.Ekle(c);
        _birlestirme.IzgarayaKoy(o);
        _siralama.Guncelle(o);
        if (!c.MetinYok) _bomKuyrugu.SonaEkle(c);
        return o;
    }

    public YuklemeSonucu Yukle(int adet)
    {
        var (okunan, alinan, disarida, uzun) = (0, 0, 0, 0);
        for (var bitti = false; !bitti;)
            lock (_kilit)                                          // küçük parçalarla: öteki ekranlar yükleme sürerken beklemesin
            {
                for (var i = 0; i < YuklemeParcasi && !bitti; i++)
                {
                    if (okunan == adet || _okunan == _giris.Ham.Length) { bitti = true; break; }
                    var (c, neden) = _giris.Hazirla(_giris.Ham[_okunan]);
                    _depo.Saat.Ilerlet(_giris.Ham[_okunan++].Zaman);
                    okunan++;
                    if (c != null) { Kaydet(c); alinan++; }
                    else if (neden == CagriGirisServisi.Red.CokUzun) uzun++;
                    else disarida++;
                }
                Bitti();
            }
        _kayit.Yaz("yukle", adet: alinan);
        Degisti?.Invoke();
        return new(okunan, alinan, disarida, uzun);
    }

    public (string? Hata, int OlayNo) Ekle(YeniCagri cagri)
    {
        if (_giris.Denetle(cagri) is { } hata) return (hata, 0);
        int no;
        lock (_kilit) { no = Kaydet(_giris.Hazirla(cagri, _depo.Saat.Simdi)).No; Bitti(); }
        _kayit.Yaz("elle_ekle", no, no);
        Degisti?.Invoke();
        return (null, no);
    }

    // ---------------------------------------------------------------- ekranın okudukları
    public GenelDurum Durum()
    {
        lock (_kilit)
        {
            var toplam = _okunan == 0 ? int.MaxValue : _giris.Ham.Length - _okunan;
            return new(_depo.Saat.Simdi, _siralama.Sayi, _olay.Atananlar().Length, _bomKuyrugu.Sayi, toplam, _bomAcik, _uyari);
        }
    }

    public OlayOzeti[] Bekleyenler() { lock (_kilit) return _olay.Ozetler(_siralama.Ekrandakiler()); }
    public OlayOzeti[] Atananlar() { lock (_kilit) return _olay.Ozetler(_olay.Atananlar()); }
    public BirimGorunumu[] Birimler() { lock (_kilit) return _olay.Birimler(); }
    public OlayOzeti[] BirlestirmeAdaylari(int olayNo) { lock (_kilit) return _depo.AcikOlay(olayNo) is { } o ? _olay.Ozetler(_birlestirme.Adaylar(o)) : []; }

    public OlayKartiBilgisi? Getir(int olayNo)
    {
        OlayKartiBilgisi kart;
        BosBirim[] boslar;
        int kavsak;
        lock (_kilit)
        {
            if (_depo.AcikOlay(olayNo) is not { } o) return null;
            (kart, boslar, kavsak) = (_olay.Kart(olayNo, o), _olay.BosBirimler(), o.Ilk.Kavsak);
        }
        return kart with { Oneriler = _oneri.Oner(kavsak, kart.Olay.Eksik, boslar) };
    }

    public OneriGrubu[] ButunBirimler(int olayNo)
    {
        BosBirim[] birimler;
        BirimTuru[] eksik;
        int kavsak;
        lock (_kilit)
        {
            if (_depo.AcikOlay(olayNo) is not { } o) return [];
            (birimler, eksik, kavsak) = (_olay.BosBirimler(o), _depo.EksikTurler(o), o.Ilk.Kavsak);
        }
        var (turler, n) = (new BirimTuru[OlayTurleri.HepsiBirim.Length], 0);
        foreach (var t in eksik) turler[n++] = t;                  // gereken türler önce
        foreach (var t in OlayTurleri.HepsiBirim) if (Array.IndexOf(eksik, t) < 0) turler[n++] = t;
        return _oneri.Oner(kavsak, turler, birimler);
    }

    public RotaCizimi? Rota(int olayNo, int birimNo)
    {
        int bas, son;
        lock (_kilit)
        {
            if (_depo.AcikOlay(olayNo) is not { } o || !_depo.Birimler.Var(birimNo)) return null;
            (bas, son) = (_depo.Birimler[birimNo].Kavsak, o.Ilk.Kavsak);
        }
        return son < 0 ? null : _rota.Rota(bas, son);
    }

    // ---------------------------------------------------------------- yönlendiricinin değişiklikleri
    public string? Ata(int olayNo, int birimNo, bool ekBirim = false) => BirimVer("ata", olayNo, birimNo, null, () => _atama.Ata(olayNo, birimNo, ekBirim));

    public string? Aktar(int olayNo, int birimNo, int eskiOlayNo) => BirimVer("aktar", olayNo, birimNo, eskiOlayNo, () => _atama.Aktar(olayNo, birimNo, eskiOlayNo));

    private string? BirimVer(string islem, int olayNo, int birimNo, int? eskiOlay, Func<string?> ver)
    {
        var onerilen = OnerilenAdlar(olayNo, birimNo);             // yol hesabı kilitten önce
        string? hata;
        string ad;
        lock (_kilit)
        {
            hata = ver();
            ad = _depo.Birimler.Var(birimNo) ? _depo.Birimler[birimNo].Ad : "?";
            if (hata == null) Bitti();
        }
        _kayit.Yaz(hata == null ? islem : islem + "_reddedildi", olayNo, birim: ad, onerilen: onerilen, eskiOlay: eskiOlay);
        Degisti?.Invoke();
        return hata;
    }

    private string[] OnerilenAdlar(int olayNo, int birimNo)
    {
        if (Getir(olayNo) is not { } kart || !_depo.Birimler.Var(birimNo)) return [];
        foreach (var g in kart.Oneriler)
        {
            if (g.Tur != _depo.Birimler[birimNo].Tur) continue;    // o türün boştaki birimleri, yakın olan önde
            var adlar = new string[g.Birimler.Length];
            for (var i = 0; i < adlar.Length; i++) adlar[i] = g.Birimler[i].Birim.Ad;
            return adlar;
        }
        return [];
    }

    public void GeriAl(int olayNo, int birimNo) => Uygula("atamayi_geri_al", () => _atama.GeriAl(olayNo, birimNo), olayNo, birimNo);
    public void OlayYerinde(int birimNo) => Uygula("olay_yerinde", () => _atama.OlayYerinde(birimNo), null, birimNo);

    private void Uygula(string islem, Func<bool> degistir, int? olay, int birimNo)
    {
        lock (_kilit)
        {
            if (!degistir()) return;
            _kayit.Yaz(islem, olay ?? _depo.Birimler[birimNo].OlayNo, birim: _depo.Birimler[birimNo].Ad);
            Bitti();
        }
        Degisti?.Invoke();
    }

    public void Kapat(int olayNo)
    {
        lock (_kilit)
        {
            if (_depo.AcikOlay(olayNo) is not { } o) return;
            _olay.Kapat(o);
            _kayit.Yaz("kapat", o.No);
            Bitti();
        }
        Degisti?.Invoke();
    }

    public void Ayir(int cagriNo)
    {
        lock (_kilit)
        {
            if (!_depo.Cagrilar.Var(cagriNo) || _birlestirme.Ayir(_depo.Cagrilar[cagriNo]) is not { } donen) return;
            _kayit.Yaz("ayir", donen.No, cagriNo);
            Bitti();
        }
        Degisti?.Invoke();
    }

    public int Birlestir(int olayNo, int digerOlayNo)
    {
        int kalan;
        lock (_kilit)
        {
            if (_depo.AcikOlay(olayNo) is not { } a || _depo.AcikOlay(digerOlayNo) is not { } b || a == b) return olayNo;
            kalan = _birlestirme.Birlestir(a, b).No;
            _kayit.Yaz("elle_birlestir", kalan);
            Bitti();
        }
        Degisti?.Invoke();
        return kalan;
    }

    // ---------------------------------------------------------------- BOM
    private async Task BomDongusu()
    {
        var sonBakis = DateTime.MinValue;
        while (!_dur.IsCancellationRequested)
        {
            if (!_bomAcik || (_bomKuyrugu.Sayi == 0 && DateTime.UtcNow - sonBakis > TimeSpan.FromSeconds(5)))
            {
                _bomAcik = await _bom.HazirMi(_dur.Token);
                sonBakis = DateTime.UtcNow;
                if (!_bomAcik) { await Task.Delay(2000, _dur.Token); continue; }
            }
            if (SiradakiCagri() is not { } c) { await Task.Delay(50, _dur.Token); continue; }
            var cevap = await _bom.Sor(c.Cagri.No, c.Metin, _dur.Token);
            _bomAcik = cevap.Durum != BomDurumu.Kapali;
            lock (_kilit) CevabiIsle(c.Cagri, cevap);
        }
    }

    // Kapanan olayın metni silindiği için kuyrukta kalan çağrıları atlanır.
    private (Cagri Cagri, string Metin)? SiradakiCagri()
    {
        lock (_kilit)
        {
            while (_bomKuyrugu.Ilk is { } d)
            {
                if (d.Deger.Metin != "") return (d.Deger, d.Deger.Metin);
                _bomKuyrugu.Cikar(d);
            }
            return null;
        }
    }

    private void CevabiIsle(Cagri c, BomCevabi cevap)
    {
        if (cevap.Durum == BomDurumu.Kapali) return;               // çağrı kuyruğun başında kalır, BOM açılınca yeniden sorulur
        _bomKuyrugu.Cikar(_bomKuyrugu.Ilk!);
        if (cevap.Durum == BomDurumu.CevapYok && ++c.BomDenemesi < EnCokBomDenemesi) { _bomKuyrugu.SonaEkle(c); return; }
        if (cevap.Durum != BomDurumu.Tamam) { _kayit.Yaz("bom_cevapsiz", c.OlayNo, c.No); return; }
        TurGeldi(c, cevap.Tur, cevap.Puan);
    }

    /// <summary>Tür ve anlam puanı yazılır, sıra güncellenir, aynı olay varsa birleştirilir. Tanınmayan tür "bilinmiyor" sayılır, puanı kullanılır.</summary>
    private void TurGeldi(Cagri c, string? tur, int puan)
    {
        var o = _depo.Olaylar[c.OlayNo];
        if (!o.Acik) return;
        (c.Tur, c.AnlamPuani) = (OlayTurleri.Bul(tur)?.Kod, puan);
        _siralama.Guncelle(o);
        if (o.Ilk == c && _birlestirme.AyniOlay(o) is { } ayni)
            _kayit.Yaz("birlestir", _birlestirme.Birlestir(o, ayni).No, c.No);
        Bitti();
    }

    /// <summary>BOM'un işi bitene kadar bekler (test ve ölçüm için).</summary>
    public async Task KuyrukBosalsin() { while (_bomKuyrugu.Sayi > 0) await Task.Delay(20, _dur.Token); }

    // ---------------------------------------------------------------- saniyelik iş, yedek, tutarlılık
    private async Task SaniyelikIs()
    {
        for (var sn = 1; ; sn++)
        {
            await Task.Delay(1000, _dur.Token);
            if (_yedekGerek) YedegiYaz();
            _kayit.DiskeYaz();
            if (sn % DenetimAraligiSn == 0) TutarliligiKoru();
            if (_depo.Cagrilar.Sayi > 0 || sn % 5 == 0) Degisti?.Invoke();
        }
    }

    private void YedegiYaz()
    {
        Yedek y;
        lock (_kilit) (y, _yedekGerek) = (YedekServisi.Kopyala(_depo, _okunan), false);
        _yedekSirasi.Wait();
        try { _yedek.Yaz(y); _uyari = null; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { _uyari = "Açık çağrı yedeği yazılamıyor. Program kapanırsa son değişiklikler kaybolur."; _yedekGerek = true; }
        finally { _yedekSirasi.Release(); }
    }

    private void YedegiYukle()
    {
        var (y, sorun) = _yedek.Oku();
        _uyari = sorun;
        if (y == null) return;
        var sira = 0;
        for (var no = 1; no <= y.SonNo; no++)                      // numaralar korunur; kapanmış çağrıların yeri boş kayıtla dolar
        {
            var k = sira < y.Cagrilar.Length && y.Cagrilar[sira].No == no ? y.Cagrilar[sira++] : null;
            var c = k == null ? new Cagri { Zaman = y.Saat, Telefon = "", Metin = "" } : _giris.Olustur(k.Zaman, k.Telefon, k.Metin, k.Enlem, k.Boylam, k.Belirsiz);
            (c.No, c.OlayNo, c.Tur, c.AnlamPuani) = (_depo.Cagrilar.Ekle(c), no, k?.Tur, k?.AnlamPuani);
            _depo.Olaylar.Ekle(new Olay { No = no, Ilk = c, Kapali = k == null, KatildigiOlay = k?.Katildigi ?? 0, ElleAyrildi = k?.ElleAyrildi ?? false });
            if (k != null) _arayan.Ekle(c);
        }
        for (var no = 1; no <= y.SonNo; no++)
        {
            if (_depo.Olaylar[no].Kapali) continue;
            var (c, o) = (_depo.Cagrilar[no], _depo.AcikOlay(no)!);
            c.OlayNo = o.No;
            c.Dugum = o.Cagrilar.SonaEkle(c);
            if (!c.MetinYok && c.AnlamPuani == null) _bomKuyrugu.SonaEkle(c);
        }
        foreach (var b in y.Birimler)
            for (var i = 1; i <= _depo.Birimler.Sayi; i++)
                if (_depo.Birimler[i] is var u && u.Ad == b.Ad) (u.Durum, u.OlayNo, u.AtandigiOlay) = (b.Durum, b.OlayNo, b.AtandigiOlay);
        _okunan = y.Okunan;
        _depo.Saat.Ilerlet(y.Saat);
        SirayiKur();
        _kayit.Yaz("yedekten_yukle", adet: y.Cagrilar.Length);
    }

    /// <summary>Sırayı ve ızgarayı kayıt tablosundan yeniden kurar.</summary>
    private void SirayiKur()
    {
        _siralama.Bosalt();
        _birlestirme.Bosalt();
        for (var i = 1; i <= _depo.Olaylar.Sayi; i++)
        {
            _birlestirme.IzgarayaKoy(_depo.Olaylar[i]);
            _siralama.Guncelle(_depo.Olaylar[i]);
        }
    }

    private void TutarliligiKoru()
    {
        lock (_kilit)
        {
            if (TutarlilikSorunu() is not { } sorun) return;
            SirayiKur();
            _kayit.Yaz("yapilar_yeniden_kuruldu: " + sorun);
        }
    }

    /// <summary>Yapılar birbirini tutuyor mu (belge 3.7.2)? Sorun yoksa null.</summary>
    public string? TutarlilikSorunu()
    {
        lock (_kilit)
        {
            var (sirada, izgarada, cagri) = (0, 0, 0);
            for (var i = 1; i <= _depo.Olaylar.Sayi; i++)
            {
                var o = _depo.Olaylar[i];
                if (_siralama.IkiYerde(o)) return $"olay {i} hem listede hem heap'te";
                if (_siralama.Icerir(o) != (o.Acik && !_depo.TamAtandi(o))) return $"olay {i} sırada olması gereken yerde değil";
                if (_birlestirme.Izgarada(o) != (o.Acik && o.Ilk.KonumKesin)) return $"olay {i} ızgarada olması gereken yerde değil";
                if (_siralama.Icerir(o)) sirada++;
                if (_birlestirme.Izgarada(o)) izgarada++;
                if (o.KatildigiOlay != 0 && o.Cagrilar.Sayi != 0) return $"katılmış olay {i} hâlâ çağrı tutuyor";
                for (var d = o.Cagrilar.Ilk; d != null; d = d.Sonraki, cagri++) if (d.Deger.OlayNo != i) return $"çağrı {d.Deger.No} yanlış olayda";
            }
            if (sirada != _siralama.Sayi || izgarada != _birlestirme.IzgaradakiSayi) return "sırada ya da ızgarada fazladan kayıt var";
            var ekran = _siralama.Ekrandakiler();
            for (var i = 1; i < ekran.Length; i++)
                if (_siralama.SabitOncelik(ekran[i]) > _siralama.SabitOncelik(ekran[i - 1])) return "ekrandaki liste sıralı değil";
            for (var i = 1; i <= _depo.Olaylar.Sayi; i++)
                if (_siralama.HeapteMi(_depo.Olaylar[i]) && _siralama.SabitOncelik(_depo.Olaylar[i]) > _siralama.SabitOncelik(ekran[^1])) return $"heap'teki olay {i} listedekinden öncelikli";
            for (var i = 1; i <= _depo.Birimler.Sayi; i++)
            {
                var u = _depo.Birimler[i];
                if ((u.Durum == BirimDurumu.Bosta) != (u.OlayNo == 0)) return $"{u.Ad} durumu ile olayı uyuşmuyor";
                if (u.OlayNo != 0 && !_depo.Olaylar[u.OlayNo].Acik) return $"{u.Ad} kapalı bir olayda";
            }
            return null;
        }
    }
}
