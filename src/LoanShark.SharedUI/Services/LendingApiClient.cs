using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LoanShark.Interfaces;

namespace LoanShark.SharedUI.Services;

public sealed class LendingApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly HttpClient _httpClient;
    private readonly IEntraAuthService _auth;

    public LendingApiClient(IEntraAuthService auth)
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
        _httpClient = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(20) };
    }
}
