namespace Vy.Sunucu.Modeller;

// Bu dosyadaki kayıtlar ekranın okuduğu görünümlerdir; asıl kayıtlar Kayitlar.cs dosyasındadır ve ekrana verilmez.

public enum OlayDurumu { Bekliyor, BirimBekliyor, Yolda, Kapandi, Birlesti }
public enum BirimDurumu { Bosta, Yolda, OlayYerinde }

/// <summary>Üst şerit: sistem saati, kuyruk ve BOM bağlantısı. Uyari, yedek yazılamazsa doludur.</summary>
public sealed record GenelDurum(DateTimeOffset Saat, int Bekleyen, int Atanan, int TurBekleyen, int KalanCagri, bool BomAcik, string? Uyari);

/// <summary>Yüklemenin sonucu. Alinan + AlanDisi + CokUzun her zaman Okunan'a eşittir.</summary>
public sealed record YuklemeSonucu(int Okunan, int Alinan, int AlanDisi, int CokUzun);

/// <summary>Olay listesindeki tek satır. Oncelik = Puan + bekleme payı; renk ve düzey sözü Puan'a göre yazılır.</summary>
public sealed record OlayOzeti(
    int No, string? Tur, int Puan, double Oncelik, int CagriSayisi, string Metin, int BeklemeDk,
    double? Enlem, double? Boylam, bool KonumBelirsiz, OlayDurumu Durum, BirimTuru[] Eksik);

/// <summary>Önceliği oluşturan sayılar (belge 3.6.2). AnlamPuani boşsa BOM cevabı gelmemiştir.</summary>
public sealed record PuanDokumu(int KelimePuani, string? Ifade, int? AnlamPuani, bool MetinYok, int BeklemeDk, double BeklemePayi, double Oncelik);

public sealed record OncekiCagri(DateTimeOffset Zaman, int OlayNo, string Metin);

/// <summary>Olayın çağrılarından biri. OncekiOlay doluysa çağrı birleştirmeyle gelmiştir ve ayrılabilir.</summary>
public sealed record CagriGorunumu(int No, DateTimeOffset Zaman, string Telefon, string Metin, int? OncekiOlay, OncekiCagri[] Gecmis);

public sealed record BirimGorunumu(int No, string Ad, BirimTuru Tur, string Istasyon, double Enlem, double Boylam, BirimDurumu Durum, int? OlayNo);

/// <summary>Listedeki birim ve olaya yol süresi. SureSn boşsa olayın konumu yoktur ya da yol bulunamamıştır.</summary>
public sealed record Oneri(BirimGorunumu Birim, int? SureSn);

public sealed record OneriGrubu(BirimTuru Tur, Oneri[] Birimler);

/// <summary>Olay kartının bütün içeriği. IstenenNo, No'dan farklıysa istenen olay bu olaya katılmıştır.</summary>
public sealed record OlayKartiBilgisi(
    int IstenenNo, OlayOzeti Olay, PuanDokumu Puan, bool AsilsizOlabilir,
    CagriGorunumu[] Cagrilar, BirimGorunumu[] Atananlar, OneriGrubu[] Oneriler);

/// <summary>Haritada çizilecek yol. Birimin kavşağından olayın kavşağına en kısa süreli yoldur.</summary>
public sealed record RotaCizimi(string SvgYolu, int SureSn);

/// <summary>Elle çağrı formu.</summary>
public sealed class YeniCagri
{
    public string Metin { get; set; } = "";
    public string Telefon { get; set; } = "";
    public double? Enlem { get; set; }
    public double? Boylam { get; set; }
}
