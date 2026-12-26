using Vy.Sunucu.Modeller;

namespace Vy.Sunucu.Arayuz;

/// <summary>
/// Ekranın arka uçtan istediği her şey. Ekran başka hiçbir sınıfı çağırmaz.
/// Şimdilik OrnekYonlendirme cevap verir; arka uç yazılınca aynı arayüzü VyMotoru ve servisleri karşılar.
/// Hata döndüren işlemler: null ise işlem yapıldı, değilse yönlendiriciye gösterilecek cümledir.
/// </summary>
public interface IYonlendirme
{
    /// <summary>Bir şey değişince çalışır; ekran kendini yeniler. En çok saniyede bir ve her düğmeden sonra.</summary>
    event Action? Degisti;

    GenelDurum Durum();

    // SiralamaServisi
    /// <summary>Önceliği en yüksek en çok 20 bekleyen olay, sıralı.</summary>
    OlayOzeti[] Bekleyenler();
    /// <summary>Gereken bütün birimleri atanmış, henüz kapanmamış olaylar.</summary>
    OlayOzeti[] Atananlar();

    // CagriGirisServisi
    YuklemeSonucu Yukle(int adet);
    /// <summary>Başarılıysa hata null, olayNo yeni olayın numarasıdır.</summary>
    (string? Hata, int OlayNo) Ekle(YeniCagri cagri);

    // OlayServisi, ArayanServisi, BirimOneriServisi, RotaServisi
    OlayKartiBilgisi? Getir(int olayNo);
    BirimGorunumu[] Birimler();
    RotaCizimi? Rota(int olayNo, int birimNo);
    void Kapat(int olayNo);

    // AtamaServisi
    string? Ata(int olayNo, int birimNo);
    void GeriAl(int olayNo, int birimNo);
    void OlayYerinde(int birimNo);

    // BirlestirmeServisi
    void Ayir(int cagriNo);
    /// <summary>İki olaydan ilk çağrısı eski olan kalır; numarası döner.</summary>
    int Birlestir(int olayNo, int digerOlayNo);
    /// <summary>Elle birleştirmede gösterilecek açık olaylar; aynı türdekiler ve yakındakiler önce.</summary>
    OlayOzeti[] BirlestirmeAdaylari(int olayNo);
}
