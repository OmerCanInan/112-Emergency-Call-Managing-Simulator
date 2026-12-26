using Vy.Sunucu.Arayuz;
using Vy.Sunucu.Ekran;
using Vy.Sunucu.OrnekVeri;

var kurucu = WebApplication.CreateBuilder(args);
kurucu.Services.AddRazorComponents().AddInteractiveServerComponents();

// Ekran yalnızca IYonlendirme arayüzünü tanır. Arka uç yazılınca değişecek tek satır budur.
kurucu.Services.AddSingleton<IYonlendirme, OrnekYonlendirme>();

var uygulama = kurucu.Build();
uygulama.UseAntiforgery();
uygulama.MapStaticAssets();
uygulama.MapRazorComponents<App>().AddInteractiveServerRenderMode();
uygulama.Run();
