using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SimpleTools.Components;
using SimpleTools.Services;

// The whole app runs in the browser (Blazor WebAssembly): PDFs are processed
// on the user's device and never uploaded anywhere.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton<IPdfService, PdfService>();
builder.Services.AddScoped<GameStorage>();

await builder.Build().RunAsync();
