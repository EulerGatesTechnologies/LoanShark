using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;
using System.Net.Http.Json;
using PeerToPeerLending.Web;
using PeerToPeerLending.UI;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddFluentUIComponents();

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    Timeout = TimeSpan.FromSeconds(5)
});

var webSettings = await new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) }
    .GetFromJsonAsync<WebSettings>("websettings.json");
var tenantId = webSettings?.AzureAd.TenantId;
var clientId = webSettings?.AzureAd.ClientId;
var apiScope = webSettings?.AzureAd.ApiScope;
var authConfigured = !string.IsNullOrWhiteSpace(tenantId) &&
    !string.IsNullOrWhiteSpace(clientId) &&
    !string.IsNullOrWhiteSpace(apiScope);

builder.Services.AddMsalAuthentication(options =>
{
    options.ProviderOptions.Authentication.Authority = authConfigured
        ? $"https://login.microsoftonline.com/{tenantId}"
        : "https://login.microsoftonline.com/common";
    options.ProviderOptions.Authentication.ClientId = clientId ?? "00000000-0000-0000-0000-000000000000";
    if (authConfigured)
    {
        options.ProviderOptions.DefaultAccessTokenScopes.Add(apiScope!);
    }
});
builder.Services.AddScoped<IAuthenticationService, WebAuthenticationService>();
builder.Services.AddScoped<WebApiClient>();

await builder.Build().RunAsync();

public sealed record WebSettings(AzureAdSettings AzureAd);
public sealed record AzureAdSettings(string? TenantId, string? ClientId, string? ApiScope);
