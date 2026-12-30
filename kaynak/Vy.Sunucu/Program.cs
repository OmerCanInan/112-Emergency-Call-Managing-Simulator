using Vy.Sunucu.Arayuz;
using Vy.Sunucu.Ekran;
using Vy.Sunucu.Motor;

var kurucu = WebApplication.CreateBuilder(args);
kurucu.Services.AddRazorComponents().AddInteractiveServerComponents();

// Ekran yalnızca IYonlendirme arayüzünü tanır; karşısında VyMotoru vardır.
// Çalışma klasörü değiştirilebilir: dotnet run --project kaynak/Vy.Sunucu -- --Calisma=C:\deneme
kurucu.Services.AddSingleton<IYonlendirme>(_ => new VyMotoru(Klasorler.Bul(kurucu.Environment.ContentRootPath, kurucu.Configuration["Calisma"])));

var uygulama = kurucu.Build();
uygulama.UseAntiforgery();
uygulama.MapStaticAssets();
uygulama.MapRazorComponents<App>().AddInteractiveServerRenderMode();
((VyMotoru)uygulama.Services.GetRequiredService<IYonlendirme>()).Baslat();   // yedek yüklenir, BOM aranır
uygulama.Run();
