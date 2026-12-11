using LoanShark.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Client;

namespace LoanShark.SharedUI.Services;

public sealed class EntraAuthService : IEntraAuthService
{
    private readonly IPublicClientApplication? _application;
    private readonly string[] _scopes;
    private string? _accessToken;

    private readonly ILogger<EntraAuthService> _logger;

    public EntraAuthService(ILogger<EntraAuthService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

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
            return null;
        }

        try
        {
            var result = await _application.AcquireTokenSilent(_scopes, account).ExecuteAsync();
            
            _accessToken = result.AccessToken;

            return _accessToken;
        }
        catch (MsalUiRequiredException msalUiRequiredException)
        {
            _logger.LogError($"{msalUiRequiredException}, exception unexpected");

            _accessToken = null;
            return null;
        }
    }
}
