using System.Diagnostics;
using System.Text.Json;
using Vy.Sunucu.Modeller;
using Vy.Sunucu.Motor;
using Vy.Sunucu.Servisler;
using Vy.Yapilar;
using static Vy.Testler.Denetim;

namespace Vy.Testler;

/// <summary>
/// 10.000 çağrıyla bütün sistem (belge 3.7.3 ve 4.3). Türler, gerçek BOM servisinden bir kez kaydedilen cevaplardır.
/// Cevap anahtarı yalnızca burada okunur; çalışan sistem onu görmez.
/// </summary>
public static class SistemTestleri
{
    public sealed record Cevap(int Sira, int Olay_no, string Olay_turu, bool Asilsiz);
    private sealed record Anahtar(Cevap[] Cevaplar);
    private sealed record BomKaydi(Dictionary<string, int> Puanlar, string?[] Turler);
    private const int Kritik = 75;

    public static async Task Calistir()
    {
        var klasor = Klasorler.Bul(AppContext.BaseDirectory);
        var ayar = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        T Oku<T>(string yol) => JsonSerializer.Deserialize<T>(File.ReadAllBytes(yol), ayar)!;
        var dogru = Oku<Anahtar>(Path.Combine(klasor.Veri, "cevap_anahtari.json")).Cevaplar;
        var bomKaydi = Oku<BomKaydi>(Path.Combine(klasor.Veri, "..", "testler", "bom_cevaplari.json"));
        var ham = Oku<JsonElement>(Path.Combine(klasor.Veri, "ham_cagrilar.json")).GetProperty("cagrilar").EnumerateArray().Select(c => c.GetProperty("metin").GetString()!.Trim()).ToArray();
        var bomTuru = new Dictionary<string, string>();
        for (var i = 0; i < ham.Length; i++) if (bomKaydi.Turler[i] is { } t) bomTuru[ham[i]] = t;

        Baslik("Bütün sistem: 10.000 çağrı, BOM kapalı");
        var (m, bom, calisma) = ServisTestleri.Yeni(null, metin => bomTuru.TryGetValue(metin, out var t) ? (t, bomKaydi.Puanlar[t]) : ("acil_degil", 0));
        bom.Acik = false;
        m.Baslat();
        var s = Stopwatch.StartNew();
        var y = m.Yukle(10_000);
        Dogru("Kayıp yok: alınan + alınmayan = 10.000", y.Okunan == 10_000 && y.Alinan + y.AlanDisi + y.CokUzun == 10_000 && m.Depo.Cagrilar.Sayi == y.Alinan,
            $"{y.Alinan} alındı, {y.AlanDisi} alan dışında, {y.CokUzun} çok uzun; {s.ElapsedMilliseconds} ms");
        Dogru("BOM kapalıyken bütün çağrılar kelime puanıyla listede", m.Durum().Bekleyen == y.Alinan);
        Dogru("Sıra doğru", SiraDogru(m));
        Dogru("Tutarlılık", m.TutarlilikSorunu() == null, m.TutarlilikSorunu() ?? "");

        // Alınan çağrı -> ham sıradaki yeri (alınmayanlar atlandığı için numaralar kayar)
        var yer = new int[y.Alinan + 1];
        for (int i = 0, no = 0; i < ham.Length; i++)
            if (no < y.Alinan && m.Depo.Cagrilar[no + 1].Metin == ham[i] && m.Depo.Cagrilar[no + 1].Zaman == HamZaman(klasor, i)) yer[++no] = i;
        Dogru("Her kayıt ham dosyadaki çağrısıyla eşleşiyor", yer.Skip(1).Zip(yer.Skip(2)).All(c => c.First < c.Second));
        bool Agir(int i) => Puani(bomKaydi, dogru[i].Olay_turu) >= Kritik;
        var agir = Enumerable.Range(0, ham.Length).Where(Agir).ToArray();
        var hafif = Enumerable.Range(0, ham.Length).Where(i => !Agir(i)).ToArray();
        double KelimeOrani(int[] k) => k.Average(i => m.Puanlama.Puanla(ham[i]).Puan >= Kritik ? 1.0 : 0);
        Console.WriteLine($"  BİLGİ  Yalnızca kelime puanı: ağır çağrının %{100 * KelimeOrani(agir):0.0}'i yakalanıyor, hafif çağrının %{100 * KelimeOrani(hafif):0.0}'i yanlış yüksek puan alıyor");

        Baslik("Bütün sistem: BOM açılıyor, türler geliyor");
        bom.Acik = true;
        s.Restart();
        while (m.Durum().TurBekleyen > 0) await Task.Delay(50);
        Dogru("Bütün türler işlendi", m.Durum().TurBekleyen == 0, $"{s.Elapsed.TotalSeconds:0.0} sn (BOM süresi hariç)");
        Dogru("Sıra doğru", SiraDogru(m));
        Dogru("Tutarlılık", m.TutarlilikSorunu() == null, m.TutarlilikSorunu() ?? "");
        Dogru("Hiçbir çağrı kaybolmadı", Enumerable.Range(1, m.Depo.Olaylar.Sayi).Sum(i => m.Depo.Olaylar[i].Cagrilar.Sayi) == y.Alinan);
        var turDogru = Enumerable.Range(1, y.Alinan).Where(n => !m.Depo.Cagrilar[n].MetinYok).Average(n => m.Depo.Cagrilar[n].Tur == dogru[yer[n]].Olay_turu ? 1.0 : 0);
        Console.WriteLine($"  BİLGİ  BOM'un türü bu çağrılarda %{100 * turDogru:0.0} doğru");

        int birlesen = 0, yanlis = 0;
        for (var n = 1; n <= y.Alinan; n++)
        {
            var c = m.Depo.Cagrilar[n];
            if (c.OlayNo == n) continue;
            birlesen++;
            if (dogru[yer[n]].Olay_no != dogru[yer[m.Depo.Olaylar[c.OlayNo].Ilk.No]].Olay_no) yanlis++;
        }
        Dogru("Kendiliğinden yanlış birleştirme en fazla %5", yanlis <= 0.05 * birlesen, $"{birlesen} birleştirmenin {yanlis} tanesi yanlış (%{100.0 * yanlis / birlesen:0.0})");
        var ayni = Enumerable.Range(1, y.Alinan).GroupBy(n => dogru[yer[n]].Olay_no).Where(g => g.Count() > 1).SelectMany(g => g.Skip(1).Select(n => m.Depo.Cagrilar[n].OlayNo == m.Depo.Cagrilar[g.First()].OlayNo)).ToArray();
        Console.WriteLine($"  BİLGİ  Aynı olayı bildiren {ayni.Length} çağrının %{100 * ayni.Average(x => x ? 1.0 : 0):0.0}'i ilk çağrıyla birleşti");

        // Kritik çağrının yeri: bekleme eşitken yalnızca puan konuşur.
        var puan = Enumerable.Range(1, y.Alinan).Select(n => (P: m.Depo.Puan(m.Depo.Cagrilar[n]), A: Agir(yer[n]))).ToArray();
        var (agirP, hafifP) = (puan.Where(p => p.A).Select(p => p.P).ToArray(), puan.Where(p => !p.A).Select(p => p.P).ToArray());
        var hafifEn = hafifP.Max();
        var hepsininUstunde = agirP.Average(p => p > hafifEn ? 1.0 : 0);
        BilinenEksik("Kritik çağrıların en az %95'i kritik olmayan bütün çağrıların üstünde", hepsininUstunde >= 0.95, $"%{100 * hepsininUstunde:0.0} (en yüksek puanlı hafif çağrı {hafifEn})");
        Console.WriteLine($"  BİLGİ  Kritik çağrı, rastgele bir hafif çağrının %{100 * agirP.Average(p => hafifP.Average(h => p > h ? 1.0 : 0)):0.0} olasılıkla üstünde");
        Console.WriteLine($"  BİLGİ  Kelime + anlam puanı: ağır çağrının %{100 * agirP.Average(p => p >= Kritik ? 1.0 : 0):0.0}'i 75 ve üzerinde; hafif çağrının %{100 * hafifP.Average(p => p >= Kritik ? 1.0 : 0):0.0}'i de öyle");
        await m.DisposeAsync();

        Baslik("Yeniden açılma: 10.000 çağrı");
        var once = Liste(m);
        s.Restart();
        var (z, _, _) = ServisTestleri.Yeni(calisma);
        Dogru("Aynı olaylar aynı sırada geri geldi", Liste(z).SequenceEqual(once), $"{once.Length} olay, {s.ElapsedMilliseconds} ms, dosya {new FileInfo(Path.Combine(calisma, "acik_cagrilar.json")).Length / 1e6:0.0} MB");
        Dogru("Tutarlılık", z.TutarlilikSorunu() == null, z.TutarlilikSorunu() ?? "");

        Baslik("Yükte işlem süreleri (10.000 çağrı bellekteyken)");
        s.Restart();
        var (_, yeni) = z.Ekle(new() { Metin = "Binada yangın var, patlama oldu", Enlem = 39.905, Boylam = 41.27 });
        z.Bekleyenler();
        Dogru("Elle eklenen çağrı 2 saniyeden kısa sürede listede", s.ElapsedMilliseconds < 2000 && z.Getir(yeni) != null, $"{s.Elapsed.TotalMilliseconds:0.0} ms");
        Rotalar(z);
        Karistir(z);
        await z.DisposeAsync();

        Baslik("Uzun bekleyen çağrı");
        var sira = new OncelikSirasi(1);
        const double hiz = 0.05;
        sira.Ekle(1, 15 - hiz * 0, 0);
        sira.Ekle(2, 90 - hiz * 24 * 60, 1);
        var gun = sira.Listede(0);
        sira.Ekle(3, 90 - hiz * 25.1 * 60, 2);
        sira.Cikar(2);
        Dogru("15 puanlı olay 24 saat sonra 90 puanlının altında, 25 saat sonra üstünde", gun == 2 && sira.Listede(0) == 1);

        Baslik("Asılsızlık işareti: eğitimde kullanılmayan son 4.000 çağrı");
        var gorulen = ham.Take(6000).Select(PuanlamaServisi.Sadelestir).ToHashSet();
        var sinama = Enumerable.Range(6000, 4000).Where(i => ham[i] != "" && !gorulen.Contains(PuanlamaServisi.Sadelestir(ham[i]))).ToArray();
        double Isaretli(bool asilsiz) => sinama.Where(i => dogru[i].Asilsiz == asilsiz).Average(i => z.Asilsizlik.AsilsizOlabilir(ham[i]) ? 1.0 : 0);
        Dogru("Gerçek çağrıların en fazla %5'i işaretli", Isaretli(false) <= 0.05, $"%{100 * Isaretli(false):0.0}; asılsızların %{100 * Isaretli(true):0.0}'i işaretli ({sinama.Length} çağrı)");
    }

    private static DateTimeOffset[]? _zamanlar;
    private static DateTimeOffset HamZaman(Klasorler k, int i) => (_zamanlar ??= [.. JsonDocument.Parse(File.ReadAllBytes(Path.Combine(k.Veri, "ham_cagrilar.json"))).RootElement.GetProperty("cagrilar").EnumerateArray().Select(c => c.GetProperty("zaman").GetDateTimeOffset())])[i];

    private static int Puani(BomKaydi k, string tur) => k.Puanlar.GetValueOrDefault(tur);

    private static int[] Liste(VyMotoru m) => [.. BeklenenSira(m).Select(o => o.No)];

    private static IEnumerable<Olay> BeklenenSira(VyMotoru m) => Enumerable.Range(1, m.Depo.Olaylar.Sayi).Select(i => m.Depo.Olaylar[i]).Where(o => o.Acik && !m.Depo.TamAtandi(o))
        .OrderByDescending(m.Siralama.SabitOncelik).ThenBy(o => o.Ilk.Zaman).ThenBy(o => o.No);

    // Bütün bekleyenler tek tek sıralanır; ekrandaki 20 olay bu listenin başıyla aynı olmalıdır.
    private static bool SiraDogru(VyMotoru m) => m.Siralama.Ekrandakiler().SequenceEqual(BeklenenSira(m).Take(20));

    private static void Rotalar(VyMotoru m)
    {
        var r = new Random(1);
        var rota = m.RotaHesabi;
        var birimler = Enumerable.Range(1, m.Depo.Birimler.Sayi).Select(i => m.Depo.Birimler[i].Kavsak).ToArray();
        var olaylar = Enumerable.Range(1, m.Depo.Cagrilar.Sayi).Select(i => m.Depo.Cagrilar[i]).Where(c => c.KonumKesin).OrderBy(_ => r.Next()).Take(300).Select(c => c.Kavsak).ToArray();
        var (dijkstra, astar, ayni, yolsuz) = (new List<double>(), new List<double>(), true, 0);
        foreach (var o in olaylar)
        {
            var s = Stopwatch.StartNew();
            var sure = rota.Ag.OlayaSureler(o, birimler);
            dijkstra.Add(s.Elapsed.TotalMilliseconds);
            var b = r.Next(birimler.Length);
            s.Restart();
            var (sn, _) = rota.Ag.Rota(birimler[b], o);
            astar.Add(s.Elapsed.TotalMilliseconds);
            if (double.IsInfinity(sn)) { yolsuz++; ayni &= double.IsInfinity(sure[b]); } else ayni &= Math.Abs(sn - sure[b]) < 1e-6 * Math.Max(1, sn);
            ayni &= rota.Sureler(o, birimler).SequenceEqual(sure) && rota.Sureler(o, birimler).SequenceEqual(sure);      // önbelleksiz, önbellekli
        }
        Dogru("Gerçek yol ağında 300 olay: Dijkstra ile A* aynı süreyi buluyor, önbellek sonucu değiştirmiyor", ayni, $"{yolsuz} olayda yol yok");
        Dogru("Tek rota en fazla 100 ms", astar.Max() <= 100, $"ortalama {astar.Average():0.0}, en çok {astar.Max():0.0} ms");
        Dogru("Bir olayın bütün birimlerine tek Dijkstra en fazla 100 ms", dijkstra.Max() <= 100, $"ortalama {dijkstra.Average():0.0}, en çok {dijkstra.Max():0.0} ms");
        var x = rota.Onbellek;
        Console.WriteLine($"  BİLGİ  Önbellek: {x.Isabet} isabet, {x.Iska} ıska");
    }

    // Afet günü: 3.000 rastgele işlem, her birinden sonra bütün yapılar karşılaştırılır.
    private static void Karistir(VyMotoru m)
    {
        var r = new Random(112);
        string? sorun = null;
        var (ata, kapat, birlestir, ayir, aktar) = (0, 0, 0, 0, 0);
        for (var i = 0; i < 3000 && sorun == null; i++)
        {
            var bekleyen = m.Bekleyenler();
            var o = bekleyen[r.Next(bekleyen.Length)];
            switch (r.Next(7))
            {
                case 0 or 1:
                    var kart = m.Getir(o.No)!;
                    foreach (var g in kart.Oneriler) if (g.Birimler.Length > 0 && m.Ata(o.No, g.Birimler[0].Birim.No) == null) ata++;
                    break;
                case 2:
                    var dolu = m.Birimler().Where(u => u.OlayNo != null).ToArray();
                    if (dolu.Length > 0) { var u = dolu[r.Next(dolu.Length)]; if (r.Next(3) == 0) m.GeriAl(u.OlayNo!.Value, u.No); else { m.OlayYerinde(u.No); m.Kapat(u.OlayNo!.Value); kapat++; } }
                    break;
                case 3: m.Birlestir(o.No, bekleyen[r.Next(bekleyen.Length)].No); birlestir++; break;
                case 4: var c = m.Getir(o.No)!.Cagrilar.FirstOrDefault(k => k.OncekiOlay != null); if (c != null) { m.Ayir(c.No); ayir++; } break;
                case 5: m.Kapat(o.No); kapat++; break;
                case 6:
                    var secenek = m.ButunBirimler(o.No).SelectMany(g => g.Birimler).ToArray();
                    if (secenek.Length == 0) break;
                    var s = secenek[r.Next(secenek.Length)].Birim;
                    if ((s.OlayNo is { } eski ? m.Aktar(o.No, s.No, eski) : m.Ata(o.No, s.No, true)) == null && s.OlayNo != null) aktar++;
                    break;
            }
            sorun = m.TutarlilikSorunu();
        }
        Dogru("3.000 rastgele işlem: her adımda bütün yapılar tutarlı", sorun == null, sorun ?? $"{ata} atama, {kapat} kapatma, {birlestir} birleştirme, {ayir} ayırma, {aktar} aktarma");
        Dogru("Sonunda sıra yine doğru", SiraDogru(m));
    }
}
