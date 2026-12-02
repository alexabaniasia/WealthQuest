using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using WealthQuest;
using WealthQuest.Services;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new("en-US");
var b = WebAssemblyHostBuilder.CreateDefault(args);
b.RootComponents.Add<App>("#app");
b.RootComponents.Add<HeadOutlet>("head::after");
b.Services.AddScoped<SupabaseFinanceService>();
b.Services.AddScoped<GameStateService>();
await b.Build().RunAsync();
