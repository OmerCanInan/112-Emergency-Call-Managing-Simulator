using Vy.Sunucu.Modeller;

namespace Vy.Sunucu.Arayuz;

/// <summary>
/// Ekranın arka uçtan istediği her şey. Ekran başka hiçbir sınıfı çağırmaz; karşılığı VyMotoru'dur.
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
    /// <summary>ekBirim: olayın beklemediği türden seçildi. Yalnızca o zaman aynı türden ikinci birim de atanabilir.</summary>
    string? Ata(int olayNo, int birimNo, bool ekBirim = false);
    /// <summary>Başka olaya giden birimi bu olaya yönlendirir. eskiOlayNo ekranda görünen olaydır; birim o arada yer değiştirdiyse aktarılmaz.</summary>
    string? Aktar(int olayNo, int birimNo, int eskiOlayNo);
    /// <summary>Bu olayda olmayan bütün birimler, durumlarıyla. Gereken türler önce; her türde süresi kısa olan önde.</summary>
    OneriGrubu[] ButunBirimler(int olayNo);
    void GeriAl(int olayNo, int birimNo);
    void OlayYerinde(int birimNo);

    // BirlestirmeServisi
    void Ayir(int cagriNo);
    /// <summary>İki olaydan ilk çağrısı eski olan kalır; numarası döner.</summary>
    int Birlestir(int olayNo, int digerOlayNo);
    /// <summary>Elle birleştirmede gösterilecek açık olaylar; aynı türdekiler ve yakındakiler önce.</summary>
    OlayOzeti[] BirlestirmeAdaylari(int olayNo);
}
