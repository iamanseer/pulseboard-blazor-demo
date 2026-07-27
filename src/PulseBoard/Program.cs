using PulseBoard.Components;
using PulseBoard.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpClient<ICoinGeckoClient, CoinGeckoClient>(http =>
{
    http.BaseAddress = new Uri("https://api.coingecko.com/api/v3/");
    http.Timeout = TimeSpan.FromSeconds(15);
    // CoinGecko's edge returns 403 for requests with no User-Agent at all
    // (HttpClient sends none by default) — this satisfies that check.
    http.DefaultRequestHeaders.UserAgent.ParseAdd("PulseBoard/1.0 (+https://github.com/)");
});

// Scoped: each browser tab (Blazor circuit) tracks its own asset + history.
builder.Services.AddScoped<PriceFeedState>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
