# 112 Acil Çağrı — Veri Yapıları projesi

Gelen acil çağrıları alır, metne çevirir, puanlar, sıraya koyar, aynı olayın çağrılarını birleştirir
ve en uygun birimleri önerir. Karar destek sistemidir: son kararı personel verir.
Bütün veriler kurgusaldır; gerçek 112 sistemi değildir.

## Yapı

| Parça | Dil | Ne yapar | Adres |
|---|---|---|---|
| `Vy/` | C# (ASP.NET Core) | Ana sistem: arayan sayfası, konum, çağrı kaydı; ileride veri yapıları ve ekranlar | `http://127.0.0.1:8200` |
| `ses/` | Python | Ses → metin (Whisper large-v3-turbo, ekran kartında) | `http://127.0.0.1:8300` (yalnızca bu bilgisayar) |
| BOM servisi | Python (ayrı depo) | Olay türü + anlam puanı | `http://127.0.0.1:8100` |

```
Vy.slnx            C# çözümü
Vy/                C# ana sistem (Program.cs, Ayarlar.cs, Motor/, Servis/, Yapilar/, wwwroot/)
Vy.Testler/        C# testleri
ses/               Python ses servisi (uv projesi)
ayarlar/vy.json    ortak ayarlar (sayılar kodda değil burada)
veri/              kurgusal test çağrıları, riskli ifadeler
Directory.Build.props  derleme çıktıları → calisma/derleme/ (git'e girmez)
```

## Gerekenler

- .NET SDK 10
- Python 3.12 ve [uv](https://docs.astral.sh/uv/)
- NVIDIA ekran kartı (önerilir; yoksa ses işlemcide ve yavaş çevrilir)

## Çalıştırma

İki terminal:

```
cd ses
uv sync
uv run python -m ses_servisi           # "Whisper hazır (cihaz: cuda)" yazısını bekle
```

```
dotnet run --project Vy                 # http://127.0.0.1:8200
```

### Telefondan (HTTPS)

Tarayıcılar mikrofona yalnızca HTTPS ile izin verir:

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
dotnet run --project Vy.Testler                       # C#: konum, servis, ses servisine iletim
cd ses && uv run python tests/test_servis.py          # Python ses servisi (sahte model)
cd ses && uv run python tests/whisper_olcum.py tests/ses_ornekleri/*.webm --baglamsiz   # gerçek Whisper ölçümü
```

## Veri lisansı

Harita verisi © OpenStreetMap katkıcıları (ODbL).
