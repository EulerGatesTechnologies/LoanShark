using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.Http.Headers;

namespace PeerToPeerLending.Client;

public sealed class LendingApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly HttpClient _httpClient;
    private readonly EntraAuthService _auth;

    public LendingApiClient(EntraAuthService auth)
    {
        _auth = auth;
#if ANDROID
        const string localApiUrl = "http://10.0.2.2:5244/";
#else
        const string localApiUrl = "http://localhost:5244/";
#endif
        var apiUrl = EntraSettings.ApiBaseUrl.Trim();
#if DEBUG
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            apiUrl = localApiUrl;
        }
#endif
        if (!string.IsNullOrWhiteSpace(apiUrl) &&
            (!Uri.TryCreate(apiUrl, UriKind.Absolute, out var baseAddress) ||
             (baseAddress.Scheme != Uri.UriSchemeHttps &&
#if !DEBUG
              true
#else
              baseAddress.Scheme != Uri.UriSchemeHttp
#endif
             )))
        {
            throw new InvalidOperationException("Configure EntraSettings.ApiBaseUrl as an absolute HTTPS URL (HTTP is allowed only in Debug builds).");
        }

        _httpClient = new HttpClient
        {
            BaseAddress = string.IsNullOrWhiteSpace(apiUrl) ? null : new Uri(apiUrl.EndsWith('/') ? apiUrl : $"{apiUrl}/"),
            Timeout = TimeSpan.FromSeconds(5)
        };
    }

    public async Task<T> GetAsync<T>(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = await SendAsync(request);
        return await ReadResponseAsync<T>(response);
    }

    public async Task<T> PostAsync<T>(string path, object payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };
        using var response = await SendAsync(request);
        return await ReadResponseAsync<T>(response);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        if (_httpClient.BaseAddress is null)
        {
            throw new HttpRequestException("No marketplace API endpoint is configured. Changes remain saved on this device until one is configured.");
        }

        if (_auth.IsConfigured)
        {
            var token = await _auth.GetAccessTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new HttpRequestException("Microsoft sign-in is unavailable. Saved changes will sync when authentication is available.");
            }

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await _httpClient.SendAsync(request);
    }

    private static async Task<T> ReadResponseAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                string.IsNullOrWhiteSpace(detail) ? response.ReasonPhrase : detail,
                inner: null,
                response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions)
            ?? throw new InvalidOperationException("The API returned an empty response.");
    }
}
