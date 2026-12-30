using System.Text.Json;
using Vy.Sunucu.Motor;

namespace Vy.Sunucu.Servisler;

/// <summary>
/// NE İŞE YARAR: Değişiklikleri calisma/islem_kaydi.jsonl dosyasının sonuna ekler: zaman, işlem, olay ve çağrı no, önerilen ve seçilen birim.
/// Çağrı metni, telefon ve konum hiçbir zaman yazılmaz.
/// </summary>
public sealed class IslemKaydiServisi : IDisposable
{
    private readonly StreamWriter _yazici;
    private readonly Lock _kilit = new();

    public IslemKaydiServisi(string klasor)
    {
        Directory.CreateDirectory(klasor);
        _yazici = new(new FileStream(Path.Combine(klasor, "islem_kaydi.jsonl"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite));
    }

    public void Yaz(string islem, int? olay = null, int? cagri = null, int? adet = null, string? birim = null, string[]? onerilen = null, int? eskiOlay = null)
    {
        var satir = JsonSerializer.Serialize(new { zaman = DateTimeOffset.Now, islem, olay, cagri, adet, birim, onerilen, eskiOlay }, Json.Ayar);
        lock (_kilit) _yazici.WriteLine(satir);
    }

    public void DiskeYaz() { lock (_kilit) _yazici.Flush(); }

    public void Dispose() { lock (_kilit) _yazici.Dispose(); }
}
