# 112 Acil Çağrı: Veri Yapıları projesi

Yazılı gelen acil çağrıları önem sırasına koyan, aynı olayın çağrılarını birleştiren ve yola göre en yakın uygun birimleri öneren karar destek sistemi. Son kararı yönlendirici verir. Bütün çağrılar kurgusaldır; bu proje gerçek 112 sistemi değildir.

Bütün veri yapıları sıfırdan yazılmıştır. `Vy.Sunucu` projesinde `List`, `Dictionary` ve LINQ ad alanları kapalıdır; yanlışlıkla kullanılırsa derleme durur.

## Çalıştırma

Gereken: [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0). İlk derlemede internet gerekir, sonra gerekmez.

```
dotnet run --project kaynak/Vy.Sunucu
```

Tarayıcıda `http://127.0.0.1:8200` adresini aç. Visual Studio'da `Vy.slnx` dosyasını açıp F5'e basmak da yeterlidir. Kapatmak için Ctrl+C.

**BOM ile:** Olay türü ve anlam puanı [bom-calisma](https://github.com/OmerCanInan/bom-calisma) servisinden gelir. Ayrı bir pencerede, o projenin klasöründe `uv run bom-calisma` çalıştır; VY servisi kendisi bulur. BOM kapalıyken de çağrılar kelime puanıyla sıralanır, açılınca eksik türler tamamlanır.

**Sıfırdan başlamak:** Program açık çağrıları `calisma/acik_cagrilar.json` dosyasında saklar ve yeniden açılınca kaldığı yerden sürer. Boş başlamak için program kapalıyken bu dosyayı sil.

## Testler

```
dotnet run -c Release --project testler/Vy.Testler            # 138 denetim, yaklaşık 20 saniye
dotnet run -c Release --project testler/Vy.Testler -- olc     # her yapı ile seçeneğinin adım ve süre ölçümü
```

Testler BOM açık olmadan çalışır: gerçek BOM servisinin 10.000 çağrıya verdiği türler `testler/bom_cevaplari.json` dosyasına kaydedilmiştir. Beklenen sonuç: 137 geçti, 0 kaldı, 1 bilinen eksik. Bilinen eksik, "kritik çağrıların %95'i bütün hafif çağrıların üstünde" hedefidir: "Buzdolabım kalp krizi geçiriyor" gibi şakalar da 95 puan alır.

## Klasörler

```
Vy.slnx
veri/                    çağrılar, riskli ifadeler ve kurallar, yol ağı, birimler, asılsızlık modeli, ayarlar, cevap anahtarı
calisma/                 çalışırken yazılan yedek ve işlem kaydı (depoya girmez)
kaynak/Vy.Yapilar/       12 veri yapısı ve algoritma dosyası; ekranı ve sunucuyu tanımaz
kaynak/Vy.Sunucu/
  Program.cs             başlangıç
  Modeller/              çağrı, olay, birim ve ekranın okuduğu görünümler
  Motor/                 VyMotoru (tek kilit), depo, ayarlar
  Servisler/             13 servis
  Arayuz/                IYonlendirme: ekranın arka uçtan istediği her şey
  ekran/                 Blazor bileşenleri
  wwwroot/               stil.css, harita.js, yazı tipleri, yol çizimleri
testler/                 yapı, servis ve bütün sistem testleri
asilsizlik/egit.py       asılsızlık modelini eğitir (yalnızca numpy)
araclar/                 yol ağını hazırlayan betik
```

## Lisanslar

Harita verisi © OpenStreetMap katkıcıları (ODbL); `veri/yollar.json` ve harita çizimi bu veriden üretilmiştir ve aynı lisansla dağıtılır. Inter ve Outfit yazı tipleri SIL Open Font License 1.1 ile dağıtılır.
