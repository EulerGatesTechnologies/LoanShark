using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using PeerToPeerLending.Core;
using PeerToPeerLending.UI;

namespace PeerToPeerLending.Client;

public sealed class OfflineLendingService : ILendingWorkspace
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private const string EncryptionKeyPrefix = "peer-to-peer-lending-cache-key-";
    private readonly LendingApiClient _api;
    private readonly EntraAuthService _auth;
    private readonly ILogger<OfflineLendingService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private CacheState _state = new();
    private string? _ownerId;
    private string? _cachePath;
    private string? _secureKeyName;

    public OfflineLendingService(LendingApiClient api, EntraAuthService auth, ILogger<OfflineLendingService> logger)
    {
        _api = api;
        _auth = auth;
        _logger = logger;
    }

    public event Action? Changed;
    public IReadOnlyList<PersonProfile> Profiles => _state.Profiles;
    public IReadOnlyList<LoanOffer> Offers => _state.Offers;
    public IReadOnlyList<LoanRequest> Requests => _state.Requests;
    public int PendingCount => _state.Outbox.Count;
    public bool IsOnline { get; private set; }
    public string? SyncError { get; private set; }

    public async Task InitializeAsync()
    {
        if (_auth.IsConfigured && !_auth.IsSignedIn)
        {
            return;
        }

        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            Changed?.Invoke();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ClearSessionAsync()
    {
        await _gate.WaitAsync();
        try
        {
            _state = new CacheState();
            _ownerId = null;
            _cachePath = null;
            _secureKeyName = null;
            IsOnline = false;
            SyncError = null;
            Changed?.Invoke();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RefreshAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            await RefreshCoreAsync();
            Changed?.Invoke();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task NotifyConnectivityChangedAsync(bool online)
    {
        if (!online)
        {
            IsOnline = false;
            Changed?.Invoke();
            return;
        }

        await RefreshAsync();
    }

    public async Task<Result<PersonProfile>> CreateProfileAsync(
        string fullName,
        ParticipantRole role,
        string region,
        string language)
    {
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            if (string.IsNullOrWhiteSpace(fullName) ||
                fullName.Length > 100 ||
                string.IsNullOrWhiteSpace(region) ||
                region.Length > 100 ||
                language is not ("en" or "zu"))
            {
                return Result<PersonProfile>.Failure(ResultErrorKind.Validation, "Enter a name and town, and choose English or isiZulu.");
            }

            var profile = new PersonProfile(Guid.NewGuid().ToString("N"), _ownerId!, fullName, role, region, language);
            _state.Profiles.Add(profile);
            Queue("api/profiles", new
            {
                id = profile.Id,
                fullName = profile.FullName,
                role = role.ToString(),
                region,
                language
            });
            await SaveAsync();
            Changed?.Invoke();
            ScheduleSync();
            return Result<PersonProfile>.Success(profile);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result<LoanRequest>> CreateRequestAsync(
        string borrowerId,
        decimal amount,
        decimal maximumAnnualRatePercent,
        int termMonths,
        string region,
        string purpose)
    {
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            var borrower = _state.Profiles.FirstOrDefault(profile =>
                profile.Id == borrowerId &&
                profile.OwnerId == _ownerId &&
                profile.Role == ParticipantRole.Borrower);
            if (borrower is null)
            {
                return Result<LoanRequest>.Failure(ResultErrorKind.Validation, "Choose a borrower profile saved on this device.");
            }

            if (amount is < 100 or > 100000 ||
                maximumAnnualRatePercent is < 0 or > LendingPolicy.MaximumAnnualRatePercent ||
                termMonths is < 1 or > 120 ||
                string.IsNullOrWhiteSpace(region) ||
                region.Length > 100 ||
                string.IsNullOrWhiteSpace(purpose) ||
                purpose.Length > 100)
            {
                return Result<LoanRequest>.Failure(ResultErrorKind.Validation, $"Check the amount, term and purpose. The temporary community rate ceiling is {LendingPolicy.MaximumAnnualRatePercent}% per year.");
            }

            var request = new LoanRequest(
                Guid.NewGuid().ToString("N"), borrowerId, amount,
                maximumAnnualRatePercent, termMonths, region, purpose);
            _state.Requests.Add(request);
            Queue("api/requests", new
            {
                id = request.Id,
                borrowerId,
                amount,
                maximumAnnualRatePercent,
                termMonths,
                region,
                purpose
            });
            await SaveAsync();
            Changed?.Invoke();
            ScheduleSync();
            return Result<LoanRequest>.Success(request);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result<LoanOffer>> CreateOfferAsync(
        string lenderId,
        decimal amount,
        decimal annualRatePercent,
        int maximumTermMonths,
        string region,
        string purpose,
        string? publicLenderName = null)
    {
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            var lender = _state.Profiles.FirstOrDefault(profile =>
                profile.Id == lenderId &&
                profile.OwnerId == _ownerId &&
                profile.Role == ParticipantRole.Lender);
            if (lender is null)
            {
                return Result<LoanOffer>.Failure(ResultErrorKind.Validation, "Choose a lender profile saved on this device.");
            }

            if (amount is < 100 or > 100000 ||
                annualRatePercent is < 0 or > LendingPolicy.MaximumAnnualRatePercent ||
                maximumTermMonths is < 1 or > 120 ||
                string.IsNullOrWhiteSpace(region) ||
                region.Length > 100 ||
                string.IsNullOrWhiteSpace(purpose) ||
                purpose.Length > 100 ||
                (!string.IsNullOrWhiteSpace(publicLenderName) && publicLenderName.Trim().Length > 100))
            {
                return Result<LoanOffer>.Failure(ResultErrorKind.Validation, $"Check the amount, term and purpose. The temporary community rate ceiling is {LendingPolicy.MaximumAnnualRatePercent}% per year.");
            }

            var offer = new LoanOffer(
                Guid.NewGuid().ToString("N"), lenderId, amount,
                annualRatePercent, maximumTermMonths, region, purpose,
                string.IsNullOrWhiteSpace(publicLenderName) ? null : publicLenderName.Trim());
            _state.Offers.Add(offer);
            Queue("api/offers", new
            {
                id = offer.Id,
                lenderId,
                amount,
                annualRatePercent,
                maximumTermMonths,
                region,
                purpose,
                publicLenderName = offer.PublicLenderName
            });
            await SaveAsync();
            Changed?.Invoke();
            ScheduleSync();
            return Result<LoanOffer>.Success(offer);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Result<IReadOnlyList<LoanMatch>>> FindMatchesAsync(string requestId)
    {
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            var request = _state.Requests.FirstOrDefault(item =>
                item.Id == requestId &&
                _state.Profiles.Any(profile =>
                    profile.Id == item.BorrowerId &&
                    profile.OwnerId == _ownerId));
            if (request is null)
            {
                return Result<IReadOnlyList<LoanMatch>>.Failure(ResultErrorKind.NotFound, "No request is available on this device.");
            }

            if (IsOnline && !IsPending(request) && !HasPendingMatchData())
            {
                try
                {
                    return Result<IReadOnlyList<LoanMatch>>.Success(await _api.GetAsync<IReadOnlyList<LoanMatch>>(
                        $"api/requests/{Uri.EscapeDataString(requestId)}/matches"));
                }
                catch (HttpRequestException exception) when (IsConnectivityFailure(exception))
                {
                    IsOnline = false;
                }
                catch (HttpRequestException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return Result<IReadOnlyList<LoanMatch>>.Failure(ResultErrorKind.NotFound, "No request exists with that ID.");
                }
            }

            return Result<IReadOnlyList<LoanMatch>>.Success(LoanMatcher.FindMatches(request, _state.Offers));
        }
        finally
        {
            await SaveAsync();
            _gate.Release();
        }
    }

    private async Task RefreshCoreAsync()
    {
        if (_auth.IsConfigured && !_auth.IsSignedIn)
        {
            IsOnline = false;
            return;
        }

        try
        {
            await SyncOutboxAsync();
            var remoteProfiles = await _api.GetAsync<IReadOnlyList<PersonProfile>>("api/profiles");
            var remoteOffers = await _api.GetAsync<IReadOnlyList<LoanOffer>>("api/offers");
            var remoteRequests = await _api.GetAsync<IReadOnlyList<LoanRequest>>("api/requests");
            _state.Profiles = Merge(remoteProfiles, _state.Profiles.Where(IsPending));
            _state.Offers = Merge(remoteOffers, _state.Offers.Where(IsPending));
            _state.Requests = Merge(remoteRequests, _state.Requests.Where(IsPending));
            IsOnline = true;
            if (_state.Outbox.Count == 0)
            {
                SyncError = null;
            }
            await SaveAsync();
        }
        catch (HttpRequestException exception) when (IsConnectivityFailure(exception))
        {
            IsOnline = false;
            await SaveAsync();
        }
    }

    private async Task SyncOutboxAsync()
    {
        while (_state.Outbox.Count > 0)
        {
            var operation = _state.Outbox[0];
            try
            {
                await _api.PostAsync<JsonElement>(operation.Path, operation.Payload);
            }
            catch (HttpRequestException exception) when (IsConnectivityFailure(exception))
            {
                IsOnline = false;
                return;
            }
            catch (HttpRequestException exception)
            {
                SyncError = exception.Message;
                Changed?.Invoke();
                return;
            }

            _state.Outbox.RemoveAt(0);
            await SaveAsync();
        }
    }

    private void Queue(string path, object payload) =>
        _state.Outbox.Add(new PendingOperation(path, JsonSerializer.SerializeToElement(payload, JsonOptions)));

    private void ScheduleSync() => _ = SyncInBackgroundAsync();

    private async Task SyncInBackgroundAsync()
    {
        try
        {
            await RefreshAsync();
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException or JsonException)
        {
            _logger.LogError(exception, "Background sync failed; the encrypted local copy remains available.");
            SyncError = exception.Message;
            Changed?.Invoke();
        }
    }

    private async Task EnsureLoadedAsync()
    {
        if (_ownerId is not null)
        {
            return;
        }

        _ownerId = _auth.IsConfigured
            ? _auth.GetCacheIdentity()
            : "local";
        var cacheIdentity = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(_ownerId)))[..24];
        _cachePath = Path.Combine(FileSystem.AppDataDirectory, $"lending-cache-{cacheIdentity}.dat");
        _secureKeyName = $"{EncryptionKeyPrefix}{cacheIdentity}";

        var encryptionKey = await GetEncryptionKeyAsync();
        if (File.Exists(_cachePath))
        {
            var encrypted = await File.ReadAllBytesAsync(_cachePath);
            if (encrypted.Length < 28)
            {
                throw new InvalidDataException("The saved lending cache is incomplete.");
            }

            var clearText = new byte[encrypted.Length - 28];
            using var aes = new AesGcm(encryptionKey, 16);
            aes.Decrypt(
                encrypted.AsSpan(0, 12),
                encrypted.AsSpan(28),
                encrypted.AsSpan(12, 16),
                clearText);
            _state = JsonSerializer.Deserialize<CacheState>(clearText, JsonOptions)
                ?? throw new InvalidDataException("The saved lending cache could not be read.");
        }
        else if (!_auth.IsConfigured)
        {
            _state = new CacheState
            {
                Profiles = DemoData.Profiles.ToList(),
                Offers = DemoData.Offers.ToList(),
                Requests = DemoData.Requests.ToList()
            };
        }
    }

    private async Task<byte[]> GetEncryptionKeyAsync()
    {
        var value = await SecureStorage.Default.GetAsync(_secureKeyName!);
        if (value is not null)
        {
            try
            {
                var existing = Convert.FromBase64String(value);
                if (existing.Length == 32)
                {
                    return existing;
                }
            }
            catch (FormatException)
            {
            }
        }

        if (File.Exists(_cachePath))
        {
            SecureStorage.Default.Remove(_secureKeyName!);
            throw new InvalidOperationException(
                "The secure key for this offline cache is unavailable. Clear the app's saved data and reconnect to recover.");
        }

        var key = RandomNumberGenerator.GetBytes(32);
        await SecureStorage.Default.SetAsync(_secureKeyName!, Convert.ToBase64String(key));
        return key;
    }

    private async Task SaveAsync()
    {
        if (_cachePath is null || _secureKeyName is null)
        {
            return;
        }

        var key = await GetEncryptionKeyAsync();
        var clearText = JsonSerializer.SerializeToUtf8Bytes(_state, JsonOptions);
        var encrypted = new byte[28 + clearText.Length];
        RandomNumberGenerator.Fill(encrypted.AsSpan(0, 12));
        using (var aes = new AesGcm(key, 16))
        {
            aes.Encrypt(
                encrypted.AsSpan(0, 12),
                clearText,
                encrypted.AsSpan(28),
                encrypted.AsSpan(12, 16));
        }

        var temporaryPath = $"{_cachePath}.tmp";
        await File.WriteAllBytesAsync(temporaryPath, encrypted);
        File.Move(temporaryPath, _cachePath, overwrite: true);
    }

    private bool IsPending<T>(T record) where T : notnull =>
        _state.Outbox.Any(operation =>
            operation.Payload.TryGetProperty("id", out var id) &&
            id.GetString() == GetId(record));

    private bool HasPendingMatchData() =>
        _state.Outbox.Any(operation => operation.Path is "api/offers" or "api/requests");

    private static string GetId<T>(T record) => record switch
    {
        PersonProfile profile => profile.Id,
        LoanOffer offer => offer.Id,
        LoanRequest request => request.Id,
        _ => ""
    };

    private static List<T> Merge<T>(IEnumerable<T> remote, IEnumerable<T> pending)
    {
        var records = remote.ToDictionary(GetId, StringComparer.Ordinal);
        foreach (var record in pending)
        {
            records.TryAdd(GetId(record), record);
        }

        return records.Values.ToList();
    }

    private static bool IsConnectivityFailure(HttpRequestException exception) =>
        exception.StatusCode is null;

    private sealed class CacheState
    {
        public List<PersonProfile> Profiles { get; set; } = [];
        public List<LoanOffer> Offers { get; set; } = [];
        public List<LoanRequest> Requests { get; set; } = [];
        public List<PendingOperation> Outbox { get; set; } = [];
    }

    private sealed record PendingOperation(string Path, JsonElement Payload);
}
