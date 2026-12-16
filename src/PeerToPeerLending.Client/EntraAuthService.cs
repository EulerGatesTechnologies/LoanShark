using Microsoft.Identity.Client;
using PeerToPeerLending.UI;

namespace PeerToPeerLending.Client;

public sealed class EntraAuthService : IAuthenticationService
{
    private readonly IPublicClientApplication? _application;
    private readonly string[] _scopes;
    private string? _accessToken;
    private string? _cacheIdentity;

    public EntraAuthService()
    {
        IsConfigured = !string.IsNullOrWhiteSpace(EntraSettings.TenantId) &&
            !string.IsNullOrWhiteSpace(EntraSettings.ClientId) &&
            !string.IsNullOrWhiteSpace(EntraSettings.ApiScope);
        if (!IsConfigured)
        {
            _scopes = [];
            return;
        }

        _scopes = [EntraSettings.ApiScope];
        _application = PublicClientApplicationBuilder
            .Create(EntraSettings.ClientId)
            .WithAuthority(AzureCloudInstance.AzurePublic, EntraSettings.TenantId)
            .Build();
    }

    public bool IsConfigured { get; }
    public bool IsSignedIn => !string.IsNullOrWhiteSpace(_cacheIdentity);
    public string GetCacheIdentity() => _cacheIdentity ?? "signed-out";

    public async Task InitializeAsync()
    {
        await GetAccessTokenAsync();
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        if (_application is null)
        {
            return null;
        }

        var account = (await _application.GetAccountsAsync()).FirstOrDefault();
        if (account is null)
        {
            _accessToken = null;
            _cacheIdentity = null;
            return null;
        }

        _cacheIdentity = account.HomeAccountId?.Identifier;
        try
        {
            var result = await _application.AcquireTokenSilent(_scopes, account).ExecuteAsync();
            _accessToken = result.AccessToken;
            _cacheIdentity = account.HomeAccountId?.Identifier;
            return _accessToken;
        }
        catch (MsalUiRequiredException)
        {
            _accessToken = null;
            return null;
        }
        catch (HttpRequestException)
        {
            _accessToken = null;
            return null;
        }
    }

    public async Task SignInAsync(Func<DeviceCodePrompt, Task> showDeviceCode)
    {
        if (_application is null)
        {
            throw new InvalidOperationException("Set the Microsoft Entra tenant, client, and API scope in EntraSettings.cs first.");
        }

        var account = (await _application.GetAccountsAsync()).FirstOrDefault();
        if (account is not null)
        {
            try
            {
                var silentResult = await _application.AcquireTokenSilent(_scopes, account).ExecuteAsync();
                _accessToken = silentResult.AccessToken;
                _cacheIdentity = account.HomeAccountId?.Identifier;
                return;
            }
            catch (MsalUiRequiredException)
            {
            }
            catch (HttpRequestException)
            {
                _cacheIdentity = account.HomeAccountId?.Identifier;
                _accessToken = null;
                return;
            }
        }

        var result = await _application
            .AcquireTokenWithDeviceCode(_scopes, code => showDeviceCode(new DeviceCodePrompt(
                code.Message,
                code.VerificationUrl,
                code.UserCode)))
            .ExecuteAsync();
        _accessToken = result.AccessToken;
        _cacheIdentity = result.Account.HomeAccountId?.Identifier;
    }

    public async Task SignOutAsync()
    {
        if (_application is not null)
        {
            foreach (var account in await _application.GetAccountsAsync())
            {
                await _application.RemoveAsync(account);
            }
        }

        _accessToken = null;
        _cacheIdentity = null;
    }

    public string? GetAccessToken() => _accessToken;
}
