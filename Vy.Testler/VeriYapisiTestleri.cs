// Veri yapılarının testleri. Her yapı hem küçük, elle izlenebilir bir örnekle hem de
// rastgele büyük bir veriyle (sonuç kaba kuvvetle ya da hazır sıralamayla karşılaştırılarak) denenir.
// Rastgele sayılar sabit tohumla üretilir: her çalıştırmada aynı veri.

using System.Text.Json;
using Vy;
using Vy.VeriYapilari;

static class VeriYapisiTestleri
{
    public static void Calistir(Action<string, bool> kontrol)
    {
        KayitTablosu(kontrol);
        HashTablosu(kontrol);
        CiftBagliListe(kontrol);
        LruOnbellek(kontrol);
        Trie(kontrol);
        IndeksliHeap(kontrol);
        SiraliListe(kontrol);
        SecmeliSiralama(kontrol);
        KdAgaci(kontrol);
        Graf(kontrol);
    }

    static void KayitTablosu(Action<string, bool> kontrol)
    {
        var tablo = new KayitTablosu<string>();
        kontrol("kayıt tablosu: boş tabloda 0, 1 ve -1 numaraları yok",
                tablo.Adet == 0 && tablo.Bul(0) is null && tablo.Bul(1) is null && tablo.Bul(-1) is null);
        int n1 = tablo.Ekle("yangın"), n2 = tablo.Ekle("kaza"), n3 = tablo.Ekle("ambulans");
        kontrol("kayıt tablosu: numaralar 1, 2, 3; kayitlar[no] doğru kaydı veriyor; verilmemiş numara (4) yok",
                (n1, n2, n3) == (1, 2, 3) && tablo.Bul(2) == "kaza" && tablo.Bul(3) == "ambulans" && tablo.Bul(4) is null);

        var buyuk = new KayitTablosu<string>();
        var kayitlar = Enumerable.Range(1, 10_000).Select(i => $"kayıt {i}").ToArray();
        foreach (var kayit in kayitlar) buyuk.Ekle(kayit);
        kontrol($"kayıt tablosu: 10.000 kayıt → {buyuk.HucreSayisi} hücre, {buyuk.BuyutmeSayisi} büyütme, her kayıt kendi numarasında",
                buyuk.Adet == 10_000 && buyuk.HucreSayisi == 16_384 && buyuk.BuyutmeSayisi == 10
                && Enumerable.Range(1, 10_000).All(no => ReferenceEquals(buyuk.Bul(no), kayitlar[no - 1])));
    }

    static void HashTablosu(Action<string, bool> kontrol)
    {
        kontrol("hash: FNV-1a bilinen değer: \"a\" → 0xE40C292C, \"\" → 0x811C9DC5",
                HashTablosu<int>.Fnv1a("a") == 0xE40C292C && HashTablosu<int>.Fnv1a("") == 0x811C9DC5);
        var ht = new HashTablosu<string>();
        ht.Ekle("C000001", "yangın");
        ht.Ekle("C000002", "kaza");
        ht.Ekle("C000001", "yangın (güncel)");
        kontrol("hash: aynı anahtar ikinci kez eklenince değeri değişir, adet 2",
                ht.Bul("C000001", out var d1) && d1 == "yangın (güncel)" && ht.Adet == 2);
        kontrol("hash: olmayan anahtar bulunmuyor", !ht.Bul("C999999", out _));
        kontrol("hash: silinen bulunmuyor, diğeri duruyor, adet 1",
                ht.Sil("C000002") && !ht.Bul("C000002", out _) && ht.Bul("C000001", out _) && ht.Adet == 1 && !ht.Sil("C000002"));

        var buyuk = new HashTablosu<int>();
        for (int i = 1; i <= 10_000; i++) buyuk.Ekle($"C{i:D6}", i);
        bool hepsi = true;
        for (int i = 1; i <= 10_000; i++) hepsi &= buyuk.Bul($"C{i:D6}", out var v) && v == i;
        kontrol($"hash: 10.000 kayıt büyütmeden sonra yerinde · {buyuk.CekmeceSayisi} çekmece, {buyuk.BuyutmeSayisi} büyütme, en uzun zincir {buyuk.EnUzunZincir()}",
                hepsi && buyuk.Adet == 10_000 && buyuk.CekmeceSayisi == 16_384 && buyuk.Adet <= HashTablosu<int>.EnFazlaDoluluk * buyuk.CekmeceSayisi);
        buyuk.SayaclariSifirla();
        for (int i = 1; i <= 10_000; i++) buyuk.Bul($"C{i:D6}", out _);
        kontrol($"hash: arama başına ortalama {(double)buyuk.Karsilastirma / 10_000:F2} karşılaştırma (O(1))",
                buyuk.Karsilastirma < 2 * 10_000);

        var dar = new HashTablosu<int>(4, buyusun: false);           // 4 çekmece, büyümez: zorla çakışma
        for (int i = 0; i < 100; i++) dar.Ekle($"K{i}", i);
        bool darHepsi = true;
        for (int i = 0; i < 100; i++) darHepsi &= dar.Bul($"K{i}", out var v) && v == i;
        for (int i = 0; i < 100; i += 2) darHepsi &= dar.Sil($"K{i}");
        for (int i = 0; i < 100; i++) darHepsi &= dar.Bul($"K{i}", out _) == (i % 2 == 1);
        kontrol($"hash: 4 çekmecede 100 kayıt (en uzun zincir {dar.EnUzunZincir()}), ekle/bul/sil zincirin her yerinde doğru",
                darHepsi && dar.Adet == 50);
    }

    static void CiftBagliListe(Action<string, bool> kontrol)
    {
        var liste = new CiftBagliListe<string>();
        var a = liste.BasaEkle("A");
        var b = liste.BasaEkle("B");
        var c = liste.BasaEkle("C");
        kontrol("çift bağlı liste: başa ekleme → C ⇄ B ⇄ A, iki yönde de doğru",
                Ileri(liste) == "CBA" && Geri(liste) == "ABC" && liste.Adet == 3);
        liste.Cikar(b);
        kontrol("çift bağlı liste: ortadan çıkarma → C ⇄ A", Ileri(liste) == "CA" && Geri(liste) == "AC" && liste.Adet == 2);
        liste.BasaTasi(a);
        kontrol("çift bağlı liste: sondakini başa taşıma → A ⇄ C", Ileri(liste) == "AC" && Geri(liste) == "CA");
        liste.Cikar(a);
        liste.Cikar(c);
        kontrol("çift bağlı liste: hepsi çıkınca baş ve son boş", liste.Bas is null && liste.Son is null && liste.Adet == 0);
        kontrol("çift bağlı liste: başka listenin düğümü çıkarılamaz",
                Firlatir(() => new CiftBagliListe<string>().Cikar(new CiftBagliListe<string>().BasaEkle("X"))));
    }

    static void LruOnbellek(Action<string, bool> kontrol)
    {
        var lru = new LruOnbellek<int>(3);
        lru.Ekle("a", 1);
        lru.Ekle("b", 2);
        lru.Ekle("c", 3);
        bool aVar = lru.Bul("a", out var aDeger);               // a en yeni olur → sıra a, c, b
        lru.Ekle("d", 4);                                       // dolu: en eski (b) atılır
        kontrol($"LRU (kapasite 3): a kullanıldı, d eklenince en eski b atıldı → [{string.Join(", ", lru.AnahtarlarYenidenEskiye())}]",
                aVar && aDeger == 1 && !lru.Bul("b", out _) && lru.Adet == 3
                && lru.AnahtarlarYenidenEskiye().SequenceEqual(["d", "a", "c"]));
        lru.Ekle("c", 30);                                      // güncelleme: kimse atılmaz, c en yeni
        kontrol("LRU: var olanı güncellemek kimseyi atmaz, onu en yeni yapar",
                lru.Bul("c", out var cDeger) && cDeger == 30 && lru.Adet == 3
                && lru.AnahtarlarYenidenEskiye().SequenceEqual(["c", "d", "a"]));
        kontrol($"LRU: isabet {lru.Isabet}, ıska {lru.Iska}", lru.Isabet == 2 && lru.Iska == 1);
    }

    static void Trie(Action<string, bool> kontrol)
    {
        var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(VyAyar.KokBul(), "veri", "riskli_kelimeler.json")));
        var trie = new Trie<string>();
        int ifadeSayisi = 0;
        foreach (var i in json.RootElement.GetProperty("ifadeler").EnumerateArray())
        {
            string ifade = i.GetProperty("ifade").GetString()!;
            trie.Ekle(ifade, ifade);
            ifadeSayisi++;
        }
        kontrol($"trie: riskli_kelimeler.json → {trie.IfadeSayisi} ifade, {trie.DugumSayisi} düğüm",
                trie.IfadeSayisi == ifadeSayisi && trie.Bul("kalp krizi", out var kk) && kk == "kalp krizi");

        var bulunan = Bulunanlar(trie, "Babam NEFES ALAMIYORDU, bilinci   kapalı!");
        kontrol($"trie: büyük harf, ek, noktalama ve çift boşluğa rağmen bulundu: {string.Join(" + ", bulunan)}",
                bulunan.SequenceEqual(["nefes alamıyor", "bilinci kapalı"]));
        kontrol("trie: kelimenin ortasından başlayan eşleşme yok (\"okanıyor\" içinde \"kanıyor\" aranmaz)",
                Bulunanlar(trie, "okanıyor").Length == 0);
        kontrol("trie: riskli ifade içermeyen metin → hiç eşleşme yok",
                Bulunanlar(trie, "Kedim ağaçta kaldı, inemiyor").Length == 0);
        kontrol("trie: ifadenin yarısı eşleşme sayılmaz (\"kalp\" ≠ \"kalp krizi\")", !trie.Bul("kalp", out _));
        kontrol("trie: Türkçe küçültme ve sadeleştirme (\"İSTANBUL'DA  Işık…\" → \"istanbul da ışık\")",
                Trie<string>.Normallestir("İSTANBUL'DA  Işık…") == "istanbul da ışık");
    }

    static void IndeksliHeap(Action<string, bool> kontrol)
    {
        var kucuk = new IndeksliHeap(enBuyukUstte: true);
        kucuk.Ekle(1, 40); kucuk.Ekle(3, 80); kucuk.Ekle(7, 95); kucuk.Ekle(9, 70); kucuk.Ekle(4, 60);
        kontrol($"heap (en büyük üstte): en acil C7 (95); heap dizisi [{string.Join(", ", kucuk.DiziKopyasi())}]",
                kucuk.Ust == 7 && kucuk.Adet == 5);
        kucuk.Degistir(1, 99);                                  // birleşen çağrı: öncelik artar
        kontrol("heap: önceliği 40 → 99 artan C1 en üste çıktı", kucuk.Ust == 1);
        kucuk.Cikar(7);                                         // ortadan çıkarma
        int[] sira = [kucuk.UstuCikar(), kucuk.UstuCikar(), kucuk.UstuCikar(), kucuk.UstuCikar()];
        kontrol($"heap: C7 ortadan çıkarıldı, kalanlar sırayla: {string.Join(", ", sira)}",
                sira.SequenceEqual([1, 3, 9, 4]) && kucuk.Adet == 0 && !kucuk.Iceriyor(7));
        kontrol("heap: aynı anahtar iki kez eklenemez",
                Firlatir(() => { var h = new IndeksliHeap(true); h.Ekle(5, 1); h.Ekle(5, 2); }));

        // Rastgele: 5.000 anahtar, 2.000 öncelik değişikliği, 1.000 ortadan çıkarma → sonuç hazır sıralamayla aynı mı?
        var rastgele = new Random(112);
        var heap = new IndeksliHeap(enBuyukUstte: true);
        var beklenen = new Dictionary<int, double>();
        for (int k = 0; k < 5_000; k++)
        {
            double p = rastgele.Next(100);                      // çok sayıda eşit öncelik: eşitlik kuralı da denenir
            heap.Ekle(k, p);
            beklenen[k] = p;
        }
        for (int i = 0; i < 2_000; i++)
        {
            int k = rastgele.Next(5_000);
            double p = rastgele.Next(100);
            heap.Degistir(k, p);
            beklenen[k] = p;
        }
        for (int i = 0; i < 1_000; i++)
        {
            int k = rastgele.Next(5_000);
            if (!heap.Iceriyor(k)) continue;
            heap.Cikar(k);
            beklenen.Remove(k);
        }
        var cikan = new List<int>();
        while (heap.Adet > 0) cikan.Add(heap.UstuCikar());
        var dogru = beklenen.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Select(x => x.Key);
        kontrol($"heap: 5.000 ekleme + 2.000 değişiklik + ortadan çıkarmalar sonrası {cikan.Count} anahtar doğru sırada çıktı",
                cikan.SequenceEqual(dogru));

        var enKucuk = new IndeksliHeap(enBuyukUstte: false);
        enKucuk.Ekle(0, 50); enKucuk.Ekle(1, 20); enKucuk.Ekle(2, 30);
        enKucuk.Degistir(0, 10);                                // Dijkstra: daha kısa yol bulundu
        kontrol("heap (en küçük üstte): süresi 50 → 10 azalan düğüm 0 en üste çıktı",
                enKucuk.UstuCikar() == 0 && enKucuk.UstuCikar() == 1 && enKucuk.UstuCikar() == 2);
    }

    static void SiraliListe(Action<string, bool> kontrol)
    {
        var oncelik = new Dictionary<int, int> { [1] = 40, [3] = 80, [7] = 95, [9] = 70, [8] = 75, [5] = 80 };
        var ekran = new SiraliListe((a, b) => oncelik[b].CompareTo(oncelik[a]));   // büyük öncelik önde
        foreach (int no in new[] { 1, 3, 7, 9, 8, 5 }) ekran.Ekle(no);
        kontrol($"sıralı liste (eklemeli): öncelik sırası [{Liste(ekran)}]; eşit öncelikte (C3, C5) önce gelen önde",
                Liste(ekran) == "7, 3, 5, 8, 9, 1");
        oncelik[1] = 99;
        ekran.YenidenYerlestir(1);
        ekran.Cikar(7);
        kontrol($"sıralı liste: önceliği artan C1 başa geçti, C7 çıktı → [{Liste(ekran)}]",
                Liste(ekran) == "1, 3, 5, 8, 9" && ekran.Adet == 5 && !ekran.Cikar(7));

        var arsiv = new SiraliListe((a, b) => a.CompareTo(b));                    // kapanış zamanı = artan
        for (int t = 1; t <= 1_000; t++) arsiv.Ekle(t);
        kontrol($"sıralı liste: zaten sıralı gelen 1.000 arşiv kaydında {arsiv.Kaydirma} kaydırma (en iyi durum O(n))",
                arsiv.Kaydirma == 0 && arsiv.Adet == 1_000);
        var ters = new SiraliListe((a, b) => a.CompareTo(b));
        for (int t = 1_000; t >= 1; t--) ters.Ekle(t);
        kontrol($"sıralı liste: ters sırada gelen 1.000 kayıtta {ters.Kaydirma} kaydırma (en kötü durum, n(n-1)/2)",
                ters.Kaydirma == 1_000 * 999 / 2 && ters[0] == 1 && ters[999] == 1_000);
    }

    static void SecmeliSiralama(Action<string, bool> kontrol)
    {
        var rastgele = new Random(112);
        var sureler = Enumerable.Range(0, 60).Select(_ => rastgele.Next(60, 1_800)).ToArray();   // 60 birim, sn
        var enIyi3 = sureler.Order().Take(3).ToArray();
        long karsilastirma = Siralama.SecmeliIlkK(sureler, sureler.Length, 3, (a, b) => a.CompareTo(b));
        kontrol($"seçmeli sıralama (ilk 3 tur): en yakın 3 birim {string.Join(", ", sureler[..3])} sn · {karsilastirma} karşılaştırma (59 + 58 + 57)",
                sureler[..3].SequenceEqual(enIyi3) && karsilastirma == 59 + 58 + 57);
    }

    static void KdAgaci(Action<string, bool> kontrol)
    {
        var rastgele = new Random(112);
        var agac = new KdAgaci();
        var noktalar = new (double X, double Y)[5_000];
        for (int i = 0; i < noktalar.Length; i++)
        {
            noktalar[i] = (rastgele.NextDouble() * 20_000, rastgele.NextDouble() * 20_000);   // 20 × 20 km
            agac.Ekle(noktalar[i].X, noktalar[i].Y, i);
        }
        var silinen = new bool[noktalar.Length];
        kontrol($"KD-ağacı: 5.000 nokta, yükseklik {agac.Yukseklik()}; 300 m aramaları kaba kuvvetle aynı",
                AramalarDogru(agac, noktalar, silinen, rastgele, out _));

        for (int i = 0; i < noktalar.Length; i += 2)
            silinen[i] = agac.Sil(noktalar[i].X, noktalar[i].Y, i);
        kontrol($"KD-ağacı: yarısı silindi ({agac.Adet} kaldı), aramalar silinenleri atlıyor",
                silinen.Count(s => s) == 2_500 && agac.Adet == 2_500 && AramalarDogru(agac, noktalar, silinen, rastgele, out _));

        agac.YenidenKur();
        bool dogru = AramalarDogru(agac, noktalar, silinen, rastgele, out double ortalamaZiyaret);
        kontrol($"KD-ağacı: yeniden kuruldu → yükseklik {agac.Yukseklik()} (log₂ 2.500 ≈ 11,3), arama başına ortalama {ortalamaZiyaret:F0} düğüm gezildi (2.500 yerine)",
                dogru && agac.DugumSayisi == 2_500 && agac.Yukseklik() <= 13 && ortalamaZiyaret < 100);
    }

    static void Graf(Action<string, bool> kontrol)
    {
        //   0 ──10── 1 ──10── 2        en kısa 0 → 2: 0-1-2 (20 sn), doğrudan yol 25 sn
        //   └─────────25──────┘        3: bağlantısız
        var kucuk = new Graf();
        for (int i = 0; i < 4; i++) kucuk.DugumEkle(i * 100, 0);
        kucuk.CiftYonluEkle(0, 1, 10);
        kucuk.CiftYonluEkle(1, 2, 10);
        kucuk.CiftYonluEkle(0, 2, 25);
        var yol = kucuk.EnKisaYol(0, 2, aYildiz: false);
        kontrol($"graf: 0 → 2 en kısa yol {string.Join("-", yol.Yol)} ({yol.SureSn} sn), doğrudan yoldan (25 sn) kısa",
                yol.SureSn == 20 && yol.Yol.SequenceEqual([0, 1, 2]));
        var ulasilamaz = kucuk.EnKisaYol(0, 3, aYildiz: true);
        kontrol("graf: bağlantısız düğüme yol yok (sonsuz süre, boş yol)", !ulasilamaz.Ulasilabilir && ulasilamaz.Yol.Length == 0);

        // 40 × 40 ızgara (100 m aralık), rastgele hızlar: Dijkstra ile A* aynı süreyi bulmalı, A* daha az gezmeli.
        var rastgele = new Random(112);
        var izgara = new Graf();
        const int N = 40;
        for (int i = 0; i < N * N; i++) izgara.DugumEkle(i % N * 100.0, i / N * 100.0);
        for (int i = 0; i < N * N; i++)
        {
            if (i % N < N - 1) izgara.CiftYonluEkle(i, i + 1, 100 / (5 + rastgele.NextDouble() * 15));
            if (i / N < N - 1) izgara.CiftYonluEkle(i, i + N, 100 / (5 + rastgele.NextDouble() * 15));
        }
        bool ayni = true;
        long dijkstraGezilen = 0, aYildizGezilen = 0;
        for (int t = 0; t < 50; t++)
        {
            int kaynak = rastgele.Next(N * N), hedef = rastgele.Next(N * N);
            var d = izgara.EnKisaYol(kaynak, hedef, aYildiz: false);
            var a = izgara.EnKisaYol(kaynak, hedef, aYildiz: true);
            ayni &= Math.Abs(d.SureSn - a.SureSn) < 1e-9 && d.Yol[0] == kaynak && d.Yol[^1] == hedef;
            dijkstraGezilen += d.GezilenDugum;
            aYildizGezilen += a.GezilenDugum;
        }
        kontrol($"graf: 1.600 kavşaklı ızgarada 50 yol · Dijkstra ile A* aynı süre · ortalama gezilen düğüm Dijkstra {dijkstraGezilen / 50}, A* {aYildizGezilen / 50}",
                ayni && aYildizGezilen < dijkstraGezilen);
    }

    // ---------------------------------------------------------------- yardımcılar

    static string Ileri(CiftBagliListe<string> l)
    {
        var s = "";
        for (var d = l.Bas; d is not null; d = d.Sonraki) s += d.Deger;
        return s;
    }

    static string Geri(CiftBagliListe<string> l)
    {
        var s = "";
        for (var d = l.Son; d is not null; d = d.Onceki) s += d.Deger;
        return s;
    }

    static string[] Bulunanlar(Trie<string> trie, string metin)
    {
        var bulunan = new List<string>();
        trie.Tara(metin, bulunan.Add);
        return [.. bulunan];
    }

    static string Liste(SiraliListe l) => string.Join(", ", Enumerable.Range(0, l.Adet).Select(i => l[i]));

    static bool Firlatir(Action islem)
    {
        try { islem(); return false; }
        catch (Exception) { return true; }
    }

    // 200 rastgele noktada 300 m yarıçaplı arama: ağacın bulduğu küme, bütün noktalara tek tek bakarak bulunanla aynı mı?
    static bool AramalarDogru(KdAgaci agac, (double X, double Y)[] noktalar, bool[] silinen, Random rastgele, out double ortalamaZiyaret)
    {
        const double R = 300;
        const int Arama = 200;
        long ziyaretOnce = agac.Ziyaret;
        for (int t = 0; t < Arama; t++)
        {
            double x = rastgele.NextDouble() * 20_000, y = rastgele.NextDouble() * 20_000;
            var agactan = new SortedSet<int>();
            agac.YaricapIcinde(x, y, R, k => agactan.Add(k));
            var kabaKuvvet = new SortedSet<int>(Enumerable.Range(0, noktalar.Length).Where(i =>
                !silinen[i] && Math.Pow(noktalar[i].X - x, 2) + Math.Pow(noktalar[i].Y - y, 2) <= R * R));
            if (!agactan.SetEquals(kabaKuvvet))
            {
                ortalamaZiyaret = 0;
                return false;
            }
        }
        ortalamaZiyaret = (double)(agac.Ziyaret - ziyaretOnce) / Arama;
        return true;
    }
}
