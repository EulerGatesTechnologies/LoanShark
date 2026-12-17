using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using PeerToPeerLending.UI;

namespace PeerToPeerLending.Web;

public sealed class WebAuthenticationService(
    IConfiguration configuration,
    AuthenticationStateProvider authenticationStateProvider,
    IAccessTokenProvider accessTokenProvider,
    NavigationManager navigation) : IAuthenticationService
{
    private string _cacheIdentity = "local";

    Task IAuthenticationService.SignOutAsync()
    {
        return SignOutAsync();
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(configuration["AzureAd:TenantId"]) &&
        !string.IsNullOrWhiteSpace(configuration["AzureAd:ClientId"]) &&
        !string.IsNullOrWhiteSpace(configuration["AzureAd:ApiScope"]);

    public bool IsSignedIn { get; private set; }
    
    public async Task InitializeAsync()
    {
        var state = await authenticationStateProvider
            .GetAuthenticationStateAsync();

        var user = state.User;

        IsSignedIn = user.Identity?.IsAuthenticated == true;

        _cacheIdentity = user.FindFirst("oid")?.Value
            ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? user.FindFirst("sub")?.Value
            ?? (IsConfigured ? "signed-out" : "local");
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        if (!IsConfigured)
        {
            return null;
        }

        var result = await accessTokenProvider.RequestAccessToken();

        if (!result.TryGetToken(out var token))
        {
            IsSignedIn = false;
            navigation.NavigateTo("authentication/login", forceLoad: true);
            return null;
        }

        IsSignedIn = true;

        return token.Value;
    }

    public Task SignInAsync(Func<DeviceCodePrompt, Task> showDeviceCode)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Set AzureAd:TenantId, AzureAd:ClientId, and AzureAd:ApiScope in the web app settings first.");
        }

        navigation.NavigateTo("authentication/login");

        return Task.CompletedTask;
    }

    public Task SignOutAsync()
    {
        navigation.NavigateTo("authentication/logout");

        return Task.CompletedTask;
    }
}
