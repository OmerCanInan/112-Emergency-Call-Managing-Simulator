using System.Globalization;
using Vy.Testler;

// Kullanım:  dotnet run -c Release --project testler/Vy.Testler              bütün testler
//            dotnet run -c Release --project testler/Vy.Testler -- olc       yapıların adım ve süre ölçümü
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is ["olc", ..]) { Olcum.Calistir(); return 0; }

YapiTestleri.Calistir();
await ServisTestleri.Calistir();
await SistemTestleri.Calistir();
Console.WriteLine($"\n{Denetim.Gecen} geçti, {Denetim.Kalan} kaldı, {Denetim.Bilinen} bilinen eksik");
return Denetim.Kalan == 0 ? 0 : 1;
