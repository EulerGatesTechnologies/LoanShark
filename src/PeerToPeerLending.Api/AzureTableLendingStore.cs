using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Data.Tables;
using Azure.Identity;
using PeerToPeerLending.Core;

namespace PeerToPeerLending.Api;

public sealed class AzureTableLendingStore : ILendingStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly TableClient _profiles;
    private readonly TableClient _offers;
    private readonly TableClient _requests;
    private readonly SemaphoreSlim _initializationGate = new(1, 1);
    private volatile bool _initialized;

    public AzureTableLendingStore(string storageAccountName)
    {
        var service = new TableServiceClient(
            new Uri($"https://{storageAccountName}.table.core.windows.net"),
            new DefaultAzureCredential());
        _profiles = service.GetTableClient("profiles");
        _offers = service.GetTableClient("offers");
        _requests = service.GetTableClient("requests");
    }

    public async Task CheckHealthAsync()
    {
        await EnsureInitializedAsync();
        await _profiles.GetEntityIfExistsAsync<TableEntity>("profiles", "health-check");
    }

    public async Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(string ownerId) =>
        await QueryAsync<PersonProfile>(_profiles, ownerId);

    public async Task<IReadOnlyList<LoanOffer>> GetOffersAsync() =>
        await QueryAsync<LoanOffer>(_offers);

    public async Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(string ownerId) =>
        await QueryAsync<LoanRequest>(_requests, ownerId);

    public async Task<Result<PersonProfile>> CreateProfileAsync(
        string ownerId,
        string id,
        string fullName,
        ParticipantRole role,
        string region,
        string language)
    {
        var profile = new PersonProfile(id, ownerId, fullName, role, region, language);
        return await InsertIdempotentlyAsync(_profiles, profile.Id, ownerId, profile);
    }

    public async Task<Result<LoanOffer>> CreateOfferAsync(
        string ownerId,
        string id,
        string lenderId,
        decimal amount,
        decimal annualRatePercent,
        int maximumTermMonths,
        string region,
        string purpose,
        string? publicLenderName = null)
    {
        var lender = await FindAsync<PersonProfile>(_profiles, lenderId);
        if (lender is null || lender.OwnerId != ownerId || lender.Role != ParticipantRole.Lender)
        {
            return Result<LoanOffer>.Failure(ResultErrorKind.Validation, "A registered lender profile that you own is required before publishing an offer.");
        }

        var offer = new LoanOffer(id, lenderId, amount, annualRatePercent, maximumTermMonths, region, purpose, publicLenderName);
        return await InsertIdempotentlyAsync(_offers, offer.Id, ownerId, offer);
    }

    public async Task<Result<LoanRequest>> CreateRequestAsync(
        string ownerId,
        string id,
        string borrowerId,
        decimal amount,
        decimal maximumAnnualRatePercent,
        int termMonths,
        string region,
        string purpose)
    {
        var borrower = await FindAsync<PersonProfile>(_profiles, borrowerId);
        if (borrower is null || borrower.OwnerId != ownerId || borrower.Role != ParticipantRole.Borrower)
        {
            return Result<LoanRequest>.Failure(ResultErrorKind.Validation, "A registered borrower profile that you own is required before publishing a request.");
        }

        var request = new LoanRequest(id, borrowerId, amount, maximumAnnualRatePercent, termMonths, region, purpose);
        return await InsertIdempotentlyAsync(_requests, request.Id, ownerId, request);
    }

    public async Task<Result<IReadOnlyList<LoanMatch>>> FindMatchesAsync(string ownerId, string requestId)
    {
        var request = await FindAsync<LoanRequest>(_requests, requestId);
        if (request is null)
        {
            return Result<IReadOnlyList<LoanMatch>>.Failure(ResultErrorKind.NotFound, "No request exists with that ID.");
        }

        var borrower = await FindAsync<PersonProfile>(_profiles, request.BorrowerId);
        if (borrower is null || borrower.OwnerId != ownerId || borrower.Role != ParticipantRole.Borrower)
        {
            return Result<IReadOnlyList<LoanMatch>>.Failure(ResultErrorKind.NotFound, "No request exists with that ID.");
        }

        return Result<IReadOnlyList<LoanMatch>>.Success(LoanMatcher.FindMatches(request, await GetOffersAsync()));
    }

    private async Task EnsureInitializedAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _initializationGate.WaitAsync();
        try
        {
            if (_initialized)
            {
                return;
            }

            await Task.WhenAll(
                _profiles.CreateIfNotExistsAsync(),
                _offers.CreateIfNotExistsAsync(),
                _requests.CreateIfNotExistsAsync());
            _initialized = true;
        }
        finally
        {
            _initializationGate.Release();
        }
    }

    private async Task<Result<T>> InsertIdempotentlyAsync<T>(TableClient table, string id, string ownerId, T value)
    {
        await EnsureInitializedAsync();
        var payload = JsonSerializer.Serialize(value, JsonOptions);
        try
        {
            await table.AddEntityAsync(new TableEntity(table.Name, id)
            {
                ["OwnerId"] = ownerId,
                ["Payload"] = payload
            });
            return Result<T>.Success(value);
        }
        catch (Azure.RequestFailedException exception) when (exception.Status == 409)
        {
            var existing = await FindAsync<T>(table, id);
            if (existing is not null &&
                await table.GetEntityIfExistsAsync<TableEntity>(table.Name, id) is { HasValue: true, Value: not null } row &&
                (string)row.Value["OwnerId"] == ownerId &&
                (string)row.Value["Payload"] == payload)
            {
                return Result<T>.Success(existing);
            }

            return Result<T>.Failure(ResultErrorKind.Conflict, "The record ID was already used for different data.");
        }
    }

    private async Task<T?> FindAsync<T>(TableClient table, string id)
    {
        await EnsureInitializedAsync();
        var result = await table.GetEntityIfExistsAsync<TableEntity>(table.Name, id);
        if (!result.HasValue || result.Value is null)
        {
            return default;
        }

        return Deserialize<T>(result.Value);
    }

    private async Task<IReadOnlyList<T>> QueryAsync<T>(TableClient table, string? ownerId = null)
    {
        await EnsureInitializedAsync();
        var filter = ownerId is null
            ? $"PartitionKey eq '{table.Name}'"
            : $"PartitionKey eq '{table.Name}' and OwnerId eq '{EscapeOData(ownerId)}'";
        var result = new List<T>();
        await foreach (var entity in table.QueryAsync<TableEntity>(filter))
        {
            result.Add(Deserialize<T>(entity));
        }

        return result;
    }

    private static T Deserialize<T>(TableEntity entity) =>
        JsonSerializer.Deserialize<T>((string)entity["Payload"], JsonOptions)
        ?? throw new InvalidDataException($"Stored {typeof(T).Name} record '{entity.RowKey}' is invalid.");

    private static string EscapeOData(string value) => value.Replace("'", "''", StringComparison.Ordinal);
}
