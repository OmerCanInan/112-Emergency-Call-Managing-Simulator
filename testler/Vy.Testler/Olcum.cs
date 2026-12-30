using System.Diagnostics;
using Vy.Sunucu.Motor;
using Vy.Sunucu.Servisler;
using Vy.Yapilar;

namespace Vy.Testler;

/// <summary>Her yapı ile seçeneğinin adım sayısı ve süresi. Süre bilgisayara göre değişir; asıl kanıt adım sayısıdır.</summary>
public static class Olcum
{
    private static void Satir(string ad, string adim, string sure = "") => Console.WriteLine($"  {ad,-58} {adim,16} {sure,12}");

    private static double Mikro(int adet, Action<int> is_)
    {
        for (var i = 0; i < Math.Min(adet, 200); i++) is_(i);
        var s = Stopwatch.StartNew();
        for (var i = 0; i < adet; i++) is_(i);
        return s.Elapsed.TotalMicroseconds / adet;
    }

    public static void Calistir()
    {
        var r = new Random(112);
        Console.WriteLine("Öncelik sırası: dolu sıraya 1 olay ekle + en üsttekini çıkar            karşılaştırma     süre (µs)");
        foreach (var n in new[] { 1_000, 10_000, 100_000 })
        {
            var s = new OncelikSirasi(20);
            for (var i = 1; i <= n; i++) s.Ekle(i, r.NextDouble() * 100, i);
            long once = s.Karsilastirma, k = n;
            var us = Mikro(5000, _ => { s.Ekle((int)++k, r.NextDouble() * 100, k); s.Cikar(s.Listede(0)); });
            Satir($"İlk 20 + indeksli heap, {n:N0} kayıt", $"{(s.Karsilastirma - once) / 5200.0:0.0}", $"{us:0.00}");
        }
        foreach (var n in new[] { 1_000, 10_000, 100_000 })
        {
            var d = Enumerable.Range(0, n).Select(_ => r.NextDouble() * 100).OrderBy(x => x).Append(0).ToArray();
            long tasinan = 0;
            var us = Mikro(1000, _ => { var x = r.NextDouble() * 100; var j = n - 1; while (j > 0 && d[j - 1] > x) { d[j] = d[j - 1]; j--; tasinan++; } d[j] = x; });
            Satir($"Seçenek: tek sıralı dizi, {n:N0} kayıt", $"{tasinan / 1200.0:N0}", $"{us:0.00}");
        }

        Console.WriteLine("\nArayan geçmişi: bir numarayı bul                                         bakılan kayıt");
        foreach (var n in new[] { 1_000, 10_000, 100_000 })
        {
            var h = new HashTablosu<string, int>(Karma.Yazi);
            var tel = Enumerable.Range(0, n).Select(i => $"0000{r.Next(10_000_000):0000000}{i}").ToArray();
            for (var i = 0; i < n; i++) h.Koy(tel[i], i);
            var once = h.Adim;
            var us = Mikro(5000, _ => h.Bul(tel[r.Next(n)], out var _));
            long bakilan = 0;
            var us2 = Mikro(300, _ => { var a = tel[r.Next(n)]; for (var i = 0; tel[i] != a; i++) bakilan++; });
            Satir($"Hash tablosu, {n:N0} numara", $"{(h.Adim - once) / 5200.0:0.00}", $"{us:0.00}");
            Satir($"Seçenek: baştan sona arama, {n:N0} numara", $"{bakilan / 500.0:N0}", $"{us2:0.0}");
        }

        var klasor = Klasorler.Bul(AppContext.BaseDirectory);
        var metinler = Json.Oku<System.Text.Json.JsonElement>(Path.Combine(klasor.Veri, "ham_cagrilar.json")).GetProperty("cagrilar").EnumerateArray().Select(c => PuanlamaServisi.Sadelestir(c.GetProperty("metin").GetString()!)).Where(m => m != "").ToArray();
        var kelime = Json.Oku<System.Text.Json.JsonElement>(Path.Combine(klasor.Veri, "riskli_kelimeler.json"));
        var ifadeler = kelime.GetProperty("ifadeler").EnumerateArray().Select(i => i.GetProperty("ifade").GetString()!)
            .Concat(kelime.GetProperty("kurallar").EnumerateArray().SelectMany(k => k.GetProperty("a").EnumerateArray().Concat(k.GetProperty("b").EnumerateArray())).Select(x => x.GetString()!)).Select(PuanlamaServisi.Sadelestir).Distinct().ToArray();
        Console.WriteLine($"\nRiskli ifadeler: {ifadeler.Length} söz, bir çağrı metni                                 bakılan harf");
        var trie = new Trie();
        for (var i = 0; i < ifadeler.Length; i++) trie.Ekle(ifadeler[i], i + 1);
        var bulunan = new Eslesme[512];
        var ilk = trie.Adim;
        var t1 = Mikro(metinler.Length, i => trie.Ara(metinler[i], bulunan));
        Satir("Trie", $"{(trie.Adim - ilk) / (metinler.Length + 200.0):0}", $"{t1:0.00}");
        long harf = 0;
        var t2 = Mikro(2000, i => { var m = metinler[i]; foreach (var f in ifadeler) for (var b = 0; b < m.Length; b++) { var j = 0; do harf++; while (b + j < m.Length && j < f.Length && m[b + j] == f[j++] && j < f.Length); } });
        Satir("Seçenek: her sözü tek tek aramak", $"{harf / 2200.0:N0}", $"{t2:0.0}");

        Console.WriteLine("\nYakındaki olaylar: 100 metre çevre (30 x 14 km alan)                     hesaplanan uzaklık");
        foreach (var n in new[] { 1_000, 10_000, 100_000 })
        {
            var g = new KareIzgara(100);
            var (x, y) = (Enumerable.Range(0, n).Select(_ => r.NextDouble() * 27000).ToArray(), Enumerable.Range(0, n).Select(_ => r.NextDouble() * 14000).ToArray());
            for (var i = 0; i < n; i++) g.Ekle(i + 1, x[i], y[i]);
            var us = Mikro(5000, _ => g.EnYakin(r.NextDouble() * 27000, r.NextDouble() * 14000, 100, _ => true));
            Satir($"Kare ızgara, {n:N0} olay (seçenek: {n:N0})", $"{g.Bakilan / 5200.0:0.00}", $"{us:0.00}");
        }

        var rota = new RotaServisi(Path.Combine(klasor.Veri, "yollar.json"), 1000);
        Console.WriteLine($"\nEn yakın kavşak: {rota.Ag.KavsakSayisi:N0} kavşak                                           bakılan kavşak");
        var kd = rota.Agac.Bakilan;
        var t3 = Mikro(5000, _ => rota.Agac.EnYakin(r.NextDouble() * 27000, r.NextDouble() * 14000));
        Satir($"KD-ağacı (seçenek: {rota.Ag.KavsakSayisi:N0})", $"{(rota.Agac.Bakilan - kd) / 5200.0:0.0}", $"{t3:0.00}");

        Console.WriteLine($"\nYol süresi: bir olay, 9 ambulans ({rota.YolSayisi:N0} yol)                               gezilen kavşak");
        var birimler = Json.Oku<System.Text.Json.JsonElement>(Path.Combine(klasor.Veri, "birimler.json")).GetProperty("birimler").EnumerateArray().Where(b => b.GetProperty("tur").GetString() == "ambulans")
            .Select(b => rota.EnYakinKavsak(b.GetProperty("enlem").GetDouble(), b.GetProperty("boylam").GetDouble())).ToArray();
        var olaylar = Enumerable.Range(0, 200).Select(_ => rota.Agac.EnYakin(9000 + r.NextDouble() * 9000, 3400 + r.NextDouble() * 6500)).ToArray();
        long gez = 0, gezA = 0, gezTek = 0;
        var d1 = Mikro(200, i => { rota.Ag.OlayaSureler(olaylar[i], birimler); gez += rota.Ag.SonGezilen; });
        var a1 = Mikro(200, i => { foreach (var b in birimler) { rota.Ag.Rota(b, olaylar[i]); gezA += rota.Ag.SonGezilen; } });
        var a2 = Mikro(200, i => { rota.Ag.Rota(birimler[0], olaylar[i]); gezTek += rota.Ag.SonGezilen; });
        long gezD = 0;
        var d2 = Mikro(200, i => { rota.Ag.OlayaSureler(olaylar[i], [birimler[0]]); gezD += rota.Ag.SonGezilen; });
        Satir("Olaydan geriye tek Dijkstra, 9 birimin hepsi", $"{gez / 400:N0}", $"{d1:N0}");
        Satir("Seçenek: her birim için ayrı A*", $"{gezA / 400:N0}", $"{a1:N0}");
        Satir("Tek birimin rotası: A*", $"{gezTek / 400:N0}", $"{a2:N0}");
        Satir("Seçenek, tek birimin rotası: Dijkstra", $"{gezD / 400:N0}", $"{d2:N0}");
        rota.Sureler(olaylar[0], birimler);
        var c1 = Mikro(2000, _ => rota.Sureler(olaylar[0], birimler));
        Satir("Önbellekte olan süreler", "0", $"{c1:0.00}");

        Console.WriteLine("\nÖnbellek: kartlar 20 olay arasında açılıyor, arada sıra değişiyor       isabet oranı");
        foreach (var kap in new[] { 100, 1000, 5000 })
        {
            var l = new LruOnbellek<long, double>(kap, Karma.Sayi);
            for (var i = 0; i < 20_000; i++)
            {
                var olay = i / 100 + r.Next(20);
                for (var b = 0; b < 19; b++) if (!l.Getir(olay * 100L + b, out _)) l.Koy(olay * 100L + b, 1);
            }
            Satir($"LRU, {kap:N0} kayıt", $"%{100.0 * l.Isabet / (l.Isabet + l.Iska):0.0}");
        }
    }
}
