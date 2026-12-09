using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using UI;
using UI.Services.Auth;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Self-hosted accounts: the API issues a JWT on /api/auth/login and /api/auth/register.
// The token lives in localStorage and is attached to API and SignalR calls.
builder.Services.AddAuthorizationCore();
builder.Services.AddSingleton<JwtAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(
  sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());
builder.Services.AddTransient<BearerTokenHandler>();

var apiBaseUrl = builder.Configuration["ApiBaseUrl"]!;

builder.Services.AddHttpClient("PartsApi", client => client.BaseAddress = new Uri(apiBaseUrl))
  .AddHttpMessageHandler<BearerTokenHandler>();

// Auth calls do not carry a token (there is none before signing in).
builder.Services.AddHttpClient("AuthApi", client => client.BaseAddress = new Uri(apiBaseUrl));

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UI.Services.CartService>();
builder.Services.AddScoped<UI.Services.FavoritesService>();
builder.Services.AddScoped<UI.Services.OrderNotificationService>();

await builder.Build().RunAsync();
