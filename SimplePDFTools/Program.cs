using SimpleTools.Components;
using SimpleTools.Services;
using Microsoft.AspNetCore.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<IPdfService, PdfService>();
builder.Services.AddHttpContextAccessor();

// Register HttpClient so components can inject System.Net.Http.HttpClient.
// Use NavigationManager.BaseUri as the BaseAddress for server-side Blazor.
builder.Services.AddScoped(sp =>
{
    var navigationManager = sp.GetRequiredService<NavigationManager>();
    return new HttpClient { BaseAddress = new Uri(navigationManager.BaseUri) };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

// Minimal API endpoints for PDF operations
app.MapPost("/api/pdf/merge", async (HttpRequest req, IPdfService pdfService) =>
{
    var form = await req.ReadFormAsync();
    var files = form.Files;
    if (files.Count == 0) return Results.BadRequest("No files provided.");

    var streams = new List<Stream>();
    foreach (var file in files)
    {
        var ms = new MemoryStream();
        await file.OpenReadStream().CopyToAsync(ms);
        ms.Position = 0;
        streams.Add(ms);
    }

    var merged = await pdfService.MergeAsync(streams);
    return Results.File(merged, "application/pdf", "merged.pdf");
});

app.MapPost("/api/pdf/split", async (HttpRequest req, IPdfService pdfService) =>
{
    var form = await req.ReadFormAsync();
    var file = form.Files.FirstOrDefault();
    if (file == null) return Results.BadRequest("No file provided.");

    using var ms = new MemoryStream();
    await file.OpenReadStream().CopyToAsync(ms);
    ms.Position = 0;

    var zip = await pdfService.SplitToZipAsync(ms);
    return Results.File(zip, "application/zip", "split-pages.zip");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
