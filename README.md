# 112 Acil Çağrı: Veri Yapıları projesi

Yazılı gelen acil çağrıları önem sırasına koyan, aynı olayın çağrılarını birleştiren ve en yakın uygun birimleri öneren karar destek sistemi. Son kararı yönlendirici verir. Bütün çağrılar kurgusaldır; bu proje gerçek 112 sistemi değildir.

## Şu anki durum

| Parça | Durum |
|---|---|
| Yönlendirici ekranı (5 parça, 9 düğme) | Yazıldı, örnek veriyle çalışıyor |
| Veri yapıları, servisler, BOM bağlantısı | Yazılmadı |

Örnek veri `OrnekVeri/OrnekYonlendirme.cs` içindedir ve geçicidir. Olay türleri, birleştirmeler ve asılsızlık işaretleri hazır dosyadan okunur. İlk 100 çağrının çoğunda rota gerçek yollardan önceden hesaplanmıştır; ötekilerde düz çizgiyle tahmin edilir ve haritada noktalı görünür. Program kapanınca hiçbir şey saklanmaz.

## Çalıştırma

Gereken: [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0). İlk derlemede internet gerekir, sonra gerekmez.

```
dotnet run --project kaynak/Vy.Sunucu
```

Tarayıcıda `http://127.0.0.1:8200` adresini aç. Visual Studio'da `Vy.slnx` dosyasını açıp F5'e basmak da yeterlidir. Kapatmak için Ctrl+C.

## Klasörler

```
Vy.slnx
veri/                    kurgusal çağrılar, riskli ifadeler, cevap anahtarı
kaynak/Vy.Sunucu/
  Program.cs             başlangıç; ekranın hangi arka uçla çalışacağı burada tek satırdır
  Modeller/              ekranın okuduğu kayıtlar, olay türleri, harita ölçüsü
  Arayuz/                IYonlendirme: ekranın arka uçtan istediği her şey
  OrnekVeri/             geçici arka uç ve hazır dosyaları
  ekran/                 Blazor bileşenleri
    AnaEkran.razor       beş parçayı birleştirir
    cagri-girisi/  olay-listesi/  harita/  arayan-listesi/  olay-karti/  ortak/
  wwwroot/               stil.css, harita.js, yazı tipleri, yol çizimleri
```

Ekran C# ile (Blazor Server) yazılmıştır. JavaScript yalnızca haritayı kaydırmak ve yakınlaştırmak için kullanılır (`harita.js`).

## Lisanslar

Harita verisi © OpenStreetMap katkıcıları (ODbL). Inter ve Outfit yazı tipleri SIL Open Font License 1.1 ile dağıtılır.
