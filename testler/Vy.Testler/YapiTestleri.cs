using Vy.Yapilar;
using static Vy.Testler.Denetim;

namespace Vy.Testler;

/// <summary>Her veri yapısı tek başına: rastgele işlemler, sonuç basit ve yavaş yöntemle karşılaştırılır (belge 3.7.1).</summary>
public static class YapiTestleri
{
    public static void Calistir()
    {
        Kayit(); Heap(); Sira(); Hash(); Liste(); Lru(); TrieTesti(); Izgara(); Kd(); YolAgiTesti(); Secmeli();
    }

    private static void Kayit()
    {
        Baslik("Kayıt tablosu");
        var t = new KayitTablosu<string>();
        for (var i = 1; i <= 100_000; i++) if (t.Ekle("k" + i) != i) throw new Exception("numara");
        Esit("100.000 kayıt eklendi", 100_000, t.Sayi);
        Dogru("Numarayla gelen kayıt doğru", Enumerable.Range(1, 100_000).All(i => t[i] == "k" + i));
        Dogru("Büyürken taşınan kayıt, eklenen başına 2'nin altında", t.Tasima < 200_000, $"{t.Tasima / 100_000.0:0.00}");
        HataVerir("0 numaralı kayıt istenince hata verir", () => _ = t[0]);
        HataVerir("Olmayan numara istenince hata verir", () => _ = t[100_001]);
    }

    private static void Heap()
    {
        Baslik("İndeksli heap");
        var r = new Random(112);
        var h = new IndeksliHeap(4);
        var d = new Dictionary<int, (double A, long I)>();
        int? EnKucuk() => d.Count == 0 ? null : d.OrderBy(k => k.Value.A).ThenBy(k => k.Value.I).ThenBy(k => k.Key).First().Key;
        var ayni = true;
        for (var i = 0; i < 20_000 && ayni; i++)
        {
            var no = r.Next(1, 400);
            switch (r.Next(4))
            {
                case 0 or 1 when !d.ContainsKey(no): var (a, k) = (r.Next(50), r.Next(5)); h.Ekle(no, a, k); d[no] = (a, k); break;
                case 2 when d.ContainsKey(no): h.Sil(no); d.Remove(no); break;
                case 3 when d.ContainsKey(no): var y = r.Next(50); h.Degistir(no, y); d[no] = (y, d[no].I); break;
            }
            ayni = h.Sayi == d.Count && (d.Count == 0 || h.EnUstteki == EnKucuk()) && h.Icerir(no) == d.ContainsKey(no);
        }
        Dogru("20.000 rastgele ekle, sil, değiştir: üstteki her adımda doğru", ayni);
        var sira = d.OrderBy(k => k.Value.A).ThenBy(k => k.Value.I).ThenBy(k => k.Key).Select(k => k.Key).ToArray();
        Dogru("Boşaltılınca kayıtlar sıralı çıkar", sira.All(n => h.UsttekiniAl() == n) && h.Sayi == 0);
        HataVerir("Boş heap'ten almak hata verir", () => h.UsttekiniAl());
        h.Ekle(7, 1);
        HataVerir("Aynı numara iki kez eklenemez", () => h.Ekle(7, 2));
        HataVerir("Olmayan numara silinemez", () => h.Sil(8));
    }

    private static void Sira()
    {
        Baslik("Öncelik sırası: ilk 20 (eklemeli sıralama) ve heap");
        var r = new Random(5);
        var s = new OncelikSirasi(20);
        var d = new Dictionary<int, (double O, long G)>();
        bool ayni = true, tekYer = true;
        for (var i = 0; i < 20_000 && ayni && tekYer; i++)
        {
            var no = r.Next(1, 300);
            if (!d.ContainsKey(no)) { var (o, g) = (r.Next(40), r.Next(1000)); s.Ekle(no, o, g); d[no] = (o, g); }
            else if (r.Next(2) == 0) { s.Cikar(no); d.Remove(no); }
            else { var o = r.Next(40); s.Degistir(no, o, d[no].G); d[no] = (o, d[no].G); }
            var beklenen = d.OrderByDescending(k => k.Value.O).ThenBy(k => k.Value.G).ThenBy(k => k.Key).Take(20).Select(k => k.Key).ToArray();
            ayni = s.Sayi == d.Count && s.ListeSayisi == beklenen.Length && beklenen.Select((n, y) => s.Listede(y) == n).All(x => x);
            tekYer = d.Keys.All(n => s.ListedeMi(n) != s.HeapteMi(n));
        }
        Dogru("20.000 rastgele işlem: ilk 20, sıralanmış düz listeyle hep aynı", ayni);
        Dogru("Her olay ya listede ya heap'te, ikisinde birden değil", tekYer);
        var e = new OncelikSirasi(2);
        e.Ekle(3, 50, 10); e.Ekle(1, 50, 20); e.Ekle(2, 50, 5);
        Dogru("Eşit öncelikte ilk gelen üstte", e.Listede(0) == 2 && e.Listede(1) == 3 && e.HeapteMi(1));
        e.Cikar(2);
        Dogru("Listeden çıkanın yerine heap'in en üstündeki gelir", e.Listede(1) == 1 && !e.HeapteMi(1));
        Dogru("Olmayan kaydı çıkarmak bir şey bozmaz", !e.Cikar(99) && e.Sayi == 2);
    }

    private static void Hash()
    {
        Baslik("Hash tablosu");
        var r = new Random(9);
        var h = new HashTablosu<string, int>(Karma.Yazi);
        var d = new Dictionary<string, int>();
        var ayni = true;
        for (var i = 0; i < 50_000 && ayni; i++)
        {
            var a = "0000 " + r.Next(3000);
            if (r.Next(3) > 0) { h.Koy(a, i); d[a] = i; }
            else ayni = h.Sil(a) == d.Remove(a);
            ayni &= h.Sayi == d.Count && h.Bul(a, out var x) == d.TryGetValue(a, out var y) && x == y;
        }
        Dogru("50.000 rastgele koy, sil, bul: sonuç aynı", ayni);
        Dogru("Kalan bütün kayıtlar bulunuyor", d.All(k => h.Bul(k.Key, out var x) && x == k.Value));
        var c = new HashTablosu<int, int>(_ => 1);
        for (var i = 0; i < 200; i++) c.Koy(i, i * i);
        c.Sil(0); c.Sil(100); c.Sil(199);
        Dogru("Hepsi aynı kutuya düşse de doğru çalışır", c.Sayi == 197 && Enumerable.Range(0, 200).All(i => c.Bul(i, out var x) == (i is not (0 or 100 or 199)) && (x == i * i || i is 0 or 100 or 199)));
    }

    private static void Liste()
    {
        Baslik("Çift bağlı liste");
        var r = new Random(3);
        var l = new CiftBagliListe<int>();
        var d = new List<CiftBagliListe<int>.Dugum>();
        for (var i = 0; i < 5_000; i++)
        {
            if (d.Count == 0 || r.Next(3) > 0)
            {
                if (r.Next(2) == 0) d.Add(l.SonaEkle(i)); else { var y = new CiftBagliListe<int>.Dugum(i); l.BasaEkle(y); d.Insert(0, y); }
            }
            else { var k = r.Next(d.Count); l.Cikar(d[k]); d.RemoveAt(k); }
        }
        var (ileri, geri) = (new List<int>(), new List<int>());
        for (var n = l.Ilk; n != null; n = n.Sonraki) ileri.Add(n.Deger);
        for (var n = l.Son; n != null; n = n.Onceki) geri.Add(n.Deger);
        geri.Reverse();
        Dogru("5.000 rastgele ekle ve çıkar: iki yönde de aynı sıra", l.Sayi == d.Count && ileri.SequenceEqual(d.Select(x => x.Deger)) && geri.SequenceEqual(ileri));
        HataVerir("Başka listenin düğümü çıkarılamaz", () => new CiftBagliListe<int>().Cikar(d[0]));
    }

    private static void Lru()
    {
        Baslik("LRU önbellek");
        var o = new LruOnbellek<int, int>(3, k => Karma.Sayi(k));
        o.Koy(1, 10); o.Koy(2, 20); o.Koy(3, 30);
        o.Getir(1, out _);
        o.Koy(4, 40);
        Dogru("Dolunca en uzun süredir kullanılmayan atılır", !o.Getir(2, out _) && o.Getir(1, out var bir) && bir == 10 && o.Getir(4, out _));
        o.Koy(1, 11);
        Dogru("Var olan anahtarın değeri değişir, sayı artmaz", o.Getir(1, out var y) && y == 11 && o.Sayi == 3);
        var r = new Random(8);
        var buyuk = new LruOnbellek<int, int>(50, k => Karma.Sayi(k));
        var sira = new List<int>();
        var ayni = true;
        for (var i = 0; i < 20_000 && ayni; i++)
        {
            var a = r.Next(120);
            var var_ = sira.Remove(a);
            ayni = buyuk.Getir(a, out var d) == var_ && (!var_ || d == a * 3);
            if (!var_) { buyuk.Koy(a, a * 3); if (sira.Count == 50) sira.RemoveAt(0); }
            sira.Add(a);
        }
        Dogru("20.000 rastgele istek: düz listeyle tutulan sırayla aynı", ayni);
    }

    private static void TrieTesti()
    {
        Baslik("Trie");
        string[] ifadeler = ["yangin", "yaniyor", "alev", "kan kaybi", "kan", "kaza", "cig", "nefes alamiyor", "soba", "silah", "silah sesi"];
        var t = new Trie();
        for (var i = 0; i < ifadeler.Length; i++) t.Ekle(ifadeler[i], i + 1);
        HashSet<(int, int)> Trie_(string m) { Span<Eslesme> b = new Eslesme[256]; var n = t.Ara(m, b); return [.. b[..n].ToArray().Select(e => (e.IfadeNo, e.Kelime))]; }
        HashSet<(int, int)> Basit(string m)
        {
            var s = new HashSet<(int, int)>();
            var k = 0;
            for (var i = 0; i < m.Length; i++)
            {
                if (i > 0 && m[i - 1] != ' ') continue;
                for (var j = 0; j < ifadeler.Length; j++) if (string.CompareOrdinal(m, i, ifadeler[j], 0, ifadeler[j].Length) == 0) s.Add((j + 1, k));
                k++;
            }
            return s;
        }
        var r = new Random(4);
        string[] sozler = [.. ifadeler.SelectMany(i => i.Split(' ')), "yangindan", "kanepe", "salev", "sobanin", "sesi", "kaybindan", "ev", "bir"];
        var ayni = true;
        for (var i = 0; i < 5_000 && ayni; i++)
        {
            var m = string.Join(' ', Enumerable.Range(0, r.Next(0, 15)).Select(_ => sozler[r.Next(sozler.Length)]));
            ayni = Trie_(m).SetEquals(Basit(m));
        }
        Dogru("5.000 rastgele metin: her ifadeyi tek tek arayanla aynı", ayni);
        Dogru("Ek almış kelime bulunur", Trie_("evde yangindan kactik").SetEquals([(1, 1)]));
        Dogru("Kelimenin ortası eşleşmez", Trie_("salev").Count == 0);
        Dogru("Boş metin", Trie_("").Count == 0);
        HataVerir("Türkçe harfli ifade sadeleştirilmeden eklenemez", () => t.Ekle("çığ", 99));
    }

    private static void Izgara()
    {
        Baslik("Kare ızgara");
        var r = new Random(6);
        var g = new KareIzgara(100);
        var d = new Dictionary<int, (double X, double Y)>();
        var ayni = true;
        for (var i = 0; i < 20_000 && ayni; i++)
        {
            var no = r.Next(1, 600);
            if (d.Remove(no)) g.Sil(no); else { d[no] = (r.Next(-300, 1200), r.Next(-300, 1200)); g.Ekle(no, d[no].X, d[no].Y); }
            var (x, y) = (r.Next(-300, 1200), r.Next(-300, 1200));
            var tek = r.Next(2) == 0;
            var beklenen = d.Where(k => !tek || k.Key % 2 == 1).Select(k => (k.Key, U: Math.Sqrt(Math.Pow(k.Value.X - x, 2) + Math.Pow(k.Value.Y - y, 2))))
                .Where(k => k.U <= 100).OrderBy(k => k.U).ThenBy(k => k.Key).Select(k => k.Key).FirstOrDefault();
            ayni = g.EnYakin(x, y, 100, n => !tek || n % 2 == 1) == beklenen && g.Sayi == d.Count;
        }
        Dogru("20.000 rastgele işlem: bütün olaylara bakanla aynı sonuç", ayni);
        var s = new KareIzgara(100);
        s.Ekle(1, 99.9, 50); s.Ekle(2, 300, 300);
        Esit("Kare sınırının öbür yanındaki olay bulunur", 1, s.EnYakin(100.1, 50, 100, _ => true));
        Esit("Tam 100 metredeki olay bulunur", 2, s.EnYakin(300, 200, 100, _ => true));
        Esit("100 metreden uzaktaki olay bulunmaz", 0, s.EnYakin(300, 199.9, 100, _ => true));
    }

    private static void Kd()
    {
        Baslik("KD-ağacı");
        var r = new Random(7);
        var ayni = true;
        for (var tur = 0; tur < 40 && ayni; tur++)
        {
            var n = r.Next(1, 800);
            var x = Enumerable.Range(0, n).Select(_ => (double)r.Next(tur % 2 == 0 ? 20 : 5000)).ToArray();   // çift turlarda bol eşit değer
            var y = Enumerable.Range(0, n).Select(_ => tur % 4 == 0 ? 5.0 : r.Next(5000)).ToArray();           // her 4 turda hepsi aynı enlemde
            var k = new KdAgaci(x, y);
            for (var i = 0; i < 200 && ayni; i++)
            {
                double px = r.Next(-100, 5100), py = r.Next(-100, 5100);
                double U(int j) => (x[j] - px) * (x[j] - px) + (y[j] - py) * (y[j] - py);
                ayni = k.EnYakin(px, py) == Enumerable.Range(0, n).OrderBy(U).ThenBy(j => j).First();
            }
        }
        Dogru("8.000 rastgele soru: bütün noktalara bakanla aynı", ayni);
        Esit("Hiç nokta yoksa -1", -1, new KdAgaci([], []).EnYakin(0, 0));
    }

    private static void YolAgiTesti()
    {
        Baslik("Yol ağı: Dijkstra ve A*");
        var r = new Random(10);
        bool dijkstra = true, astar = true, rota = true;
        for (var tur = 0; tur < 400; tur++)
        {
            var n = r.Next(2, 8);
            var (x, y) = (Enumerable.Range(0, n).Select(_ => (double)r.Next(1000)).ToArray(), Enumerable.Range(0, n).Select(_ => (double)r.Next(1000)).ToArray());
            var yollar = Enumerable.Range(0, r.Next(1, n * 2)).Select(_ => { var a = r.Next(n); var b = (a + r.Next(1, n)) % n; return new Yol(a, b, r.Next(1, 100), r.Next(3) == 0); }).ToArray();
            var ag = new YolAgi(x, y, yollar);
            var hedef = r.Next(n);
            var sure = ag.OlayaSureler(hedef, [.. Enumerable.Range(0, n)]);
            for (var b = 0; b < n; b++)
            {
                var dogru = ButunYollar(yollar, n, b, hedef);
                dijkstra &= sure[b] == dogru;
                var (s, k) = ag.Rota(b, hedef);
                astar &= s == dogru;
                rota &= double.IsInfinity(s) ? k.Length == 0 : k[0] == b && k[^1] == hedef && YolSuresi(yollar, k) == s;
            }
        }
        Dogru("400 küçük ağ: Dijkstra, bütün yolları deneyenle aynı süre", dijkstra);
        Dogru("A* aynı süreyi bulur", astar);
        Dogru("Dönen kavşaklar gerçekten bağlı ve süreleri toplamı tutuyor", rota);
        var tek = new YolAgi([0, 100, 200], [0, 0, 0], [new(0, 1, 10, true)]);
        Dogru("Tek yönlü yolda ters yön kapalı", tek.OlayaSureler(1, [0])[0] == 10 && double.IsInfinity(tek.OlayaSureler(0, [1])[0]));
        Dogru("Ulaşılamayan kavşak: süre sonsuz, yol boş", double.IsInfinity(tek.OlayaSureler(2, [0])[0]) && tek.Rota(0, 2).Kavsaklar.Length == 0);
    }

    private static double ButunYollar(Yol[] yollar, int n, int bas, int hedef)
    {
        var gezildi = new bool[n];
        double Dene(int k)
        {
            if (k == hedef) return 0;
            gezildi[k] = true;
            var en = double.PositiveInfinity;
            foreach (var y in yollar)
            {
                if (y.Bas == k && !gezildi[y.Son]) en = Math.Min(en, y.Saniye + Dene(y.Son));
                if (!y.TekYon && y.Son == k && !gezildi[y.Bas]) en = Math.Min(en, y.Saniye + Dene(y.Bas));
            }
            gezildi[k] = false;
            return en;
        }
        return Dene(bas);
    }

    private static double YolSuresi(Yol[] yollar, int[] k) => k.Zip(k.Skip(1)).Sum(c =>
        yollar.Where(y => (y.Bas == c.First && y.Son == c.Second) || (!y.TekYon && y.Son == c.First && y.Bas == c.Second)).Min(y => (double)y.Saniye));

    private static void Secmeli()
    {
        Baslik("Seçmeli sıralama");
        var r = new Random(11);
        var ayni = true;
        for (var i = 0; i < 2_000 && ayni; i++)
        {
            var d = Enumerable.Range(0, r.Next(0, 30)).Select(_ => r.Next(6) == 0 ? double.PositiveInfinity : r.Next(20)).ToArray();
            var adet = r.Next(0, 31);                          // hem ilk birkaçı hem tamamı
            ayni = SecmeliSiralama.EnKucukler(d, adet).SequenceEqual(Enumerable.Range(0, d.Length).OrderBy(j => d[j]).ThenBy(j => j).Take(adet));
        }
        Dogru("2.000 rastgele dizi: ilk birkaçı da tamamı da hazır sıralamayla aynı", ayni);
    }
}
