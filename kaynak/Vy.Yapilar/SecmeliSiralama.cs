namespace Vy.Yapilar;

/// <summary>
/// NE İŞE YARAR: Bir dizinin en küçük değerlerinin yerini, küçükten büyüğe bulur.
/// KULLANAN: BirimOneriServisi (bir türün bütün birimleri, süreye göre), BirlestirmeServisi (en uygun 8 aday).
/// NASIL: Her turda kalanların en küçüğü seçilir ve başa alınır. İstenen sayıya ulaşılınca durulur; 8 aday için 10.000 olayın tamamı sıralanmaz.
/// ADIM: tur x n.
/// </summary>
public static class SecmeliSiralama
{
    public static int[] EnKucukler(double[] degerler, int adet)
    {
        var yer = new int[degerler.Length];
        for (var i = 0; i < yer.Length; i++) yer[i] = i;
        if (adet > yer.Length) adet = yer.Length;
        for (var tur = 0; tur < adet; tur++)
        {
            var en = tur;
            for (var i = tur + 1; i < yer.Length; i++)
                if (degerler[yer[i]] < degerler[yer[en]] || (degerler[yer[i]] == degerler[yer[en]] && yer[i] < yer[en])) en = i;
            (yer[tur], yer[en]) = (yer[en], yer[tur]);
        }
        var sonuc = new int[adet];
        for (var i = 0; i < adet; i++) sonuc[i] = yer[i];
        return sonuc;
    }
}
