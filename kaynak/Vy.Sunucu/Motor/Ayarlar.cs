using System.Text.Json;
using System.Text.Json.Serialization;
using Vy.Sunucu.Modeller;

namespace Vy.Sunucu.Motor;

/// <summary>veri/ayarlar.json: kod değişmeden ayarlanan sayılar ve olay türü - birim eşlemesi (belge 3.4.7).</summary>
public sealed record Ayarlar(
    double BeklemeHizi, int BosMetinPuani, double BirlestirmeMetre, double BirlestirmeDakika, double BelirsizMetre,
    int EkrandakiOlay, int RotaOnbellegi, int EnUzunMetin, string BomAdresi, double BomZamanSiniriSn, OlayTuru[] Turler);

/// <summary>Programın okuduğu ve yazdığı klasörler.</summary>
public sealed record Klasorler(string Veri, string Calisma)
{
    /// <summary>veri/ klasörünü verilen yerden yukarı doğru arar; calisma/ onun yanındadır.</summary>
    public static Klasorler Bul(string baslangic, string? calisma = null)
    {
        for (var k = new DirectoryInfo(baslangic); k != null; k = k.Parent)
            if (File.Exists(Path.Combine(k.FullName, "veri", "ayarlar.json")))
                return new(Path.Combine(k.FullName, "veri"), calisma ?? Path.Combine(k.FullName, "calisma"));
        throw new DirectoryNotFoundException("veri/ayarlar.json bulunamadı. Programı proje klasörünün içinden çalıştır.");
    }
}

public static class Json
{
    public static readonly JsonSerializerOptions Ayar = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static T Oku<T>(string yol)
    {
        using var d = File.OpenRead(yol);
        return JsonSerializer.Deserialize<T>(d, Ayar) ?? throw new InvalidDataException($"{yol} boş.");
    }
}
