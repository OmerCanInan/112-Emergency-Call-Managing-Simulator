# 112 Acil Çağrı — Veri Yapıları projesi

Yazılı gelen acil çağrıları alır, puanlar, sıraya koyar, aynı olayın çağrılarını birleştirir
ve en uygun birimleri önerir. Karar destek sistemidir: son kararı personel verir.
Bütün veriler kurgusaldır; gerçek 112 sistemi değildir.

## Yapı

| Parça | Dil | Ne yapar | Adres |
|---|---|---|---|
| `Vy/` | C# (ASP.NET Core) | Ana sistem: arayan sayfası, konum, çağrı kaydı; ileride veri yapıları ve ekranlar | `http://127.0.0.1:8200` |
| BOM servisi | Python (ayrı depo) | Olay türü + anlam puanı | `http://127.0.0.1:8100` |

```
Vy.slnx            C# çözümü
Vy/                C# ana sistem (Program.cs, Ayarlar.cs, Motor/, Servis/, VeriYapilari/, wwwroot/)
Vy.Testler/        C# testleri
ayarlar/vy.json    ortak ayarlar (sayılar kodda değil burada)
veri/              kurgusal test çağrıları, riskli ifadeler
Directory.Build.props  derleme çıktıları → calisma/derleme/ (git'e girmez)
```

## Gerekenler

- .NET SDK 10

## Çalıştırma

```
dotnet run --project Vy                 # http://127.0.0.1:8200
```

### Telefondan (HTTPS)

Tarayıcılar konumu yalnızca HTTPS ile verir:

```
winget install FiloSottile.mkcert
mkcert -install
mkdir calisma\sertifika
mkcert -cert-file calisma\sertifika\sertifika.pem -key-file calisma\sertifika\anahtar.pem <bilgisayarın IP'si> localhost 127.0.0.1
dotnet run --project Vy -- --ag         # https://<bilgisayarın IP'si>:8200
```

Telefonun mkcert kök sertifikasına (`mkcert -CAROOT` klasöründeki `rootCA.pem`) güvenmesi gerekir.

## Testler

```
dotnet run --project Vy.Testler                       # konum, servis, veri yapıları
```

## Veri lisansı

Harita verisi © OpenStreetMap katkıcıları (ODbL).
