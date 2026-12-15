using Chess.Web.Components;
using Chess.Web.Streaming;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<GamesApiOptions>(builder.Configuration.GetSection(GamesApiOptions.SectionName));
// All games are streamed from GamesApi.
builder.Services.AddHttpClient<GamesApiClient>((services, client) =>
{
    var options = services.GetRequiredService<IOptions<GamesApiOptions>>().Value;
    client.BaseAddress = options.ResolveBaseAddress(services.GetRequiredService<IConfiguration>());
    // A game stream stays open for the whole game.
    client.Timeout = Timeout.InfiniteTimeSpan;
});

var app = builder.Build();

app.MapDefaultEndpoints();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
