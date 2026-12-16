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
        const string localApiUrl = "http://10.0.2.2:5000/";
#else
        const string localApiUrl = "http://localhost:5000/";
#endif
        var apiUrl = string.IsNullOrWhiteSpace(EntraSettings.ApiBaseUrl)
            ? localApiUrl
            : EntraSettings.ApiBaseUrl;
        _httpClient = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(5) };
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
