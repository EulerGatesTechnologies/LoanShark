using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace LoanShark.SharedUI.Services;

public class StandardAuthorizationService(HttpClient httpClient) : IAuthorizationService
{
    public async Task<(bool Success, string ErrorMessage)> RegisterAsync(string email, string password)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync("/api/users/register", new { Email = email, Password = password });
            if (response.IsSuccessStatusCode)
                return (true, string.Empty);

            var errorContent = await response.Content.ReadAsStringAsync();
            return (false, string.IsNullOrWhiteSpace(errorContent) ? $"API returned {response.StatusCode}" : errorContent);
        }
        catch (Exception ex)
        {
            return (false, $"Network error: {ex.Message}");
        }
    }

    public async Task<(string? Token, string ErrorMessage)> LoginAsync(string email, string password)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync("/api/users/login", new { Email = email, Password = password });
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                return (result?.Token, string.Empty);
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            return (null, string.IsNullOrWhiteSpace(errorContent) ? $"API returned {response.StatusCode}" : errorContent);
        }
        catch (Exception ex)
        {
            return (null, $"Network error: {ex.Message}");
        }
    }

    public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements)
    {
        throw new NotImplementedException();
    }

    public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName)
    {
        throw new NotImplementedException();
    }
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
}
