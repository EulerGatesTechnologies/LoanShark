using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Data.Tables;
using Azure.Identity;
using PeerToPeerLending.Api.Dtos;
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

    public async Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(GetProfileInput getProfileInput) =>
        await QueryAsync<PersonProfile>(_profiles, getProfileInput.OwnerId);

    public Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(GetRequestsInput getRequestsInput)
    {
        throw new NotImplementedException();
    }

    public async Task<IReadOnlyList<LoanOffer>> GetOffersAsync() => await QueryAsync<LoanOffer>(_offers);
    
    public async Task<PersonProfile> CreateProfileAsync(CreateProfileInput createProfileInput)
    {
        var profile = new PersonProfile(createProfileInput.Id, createProfileInput.OwnerId, createProfileInput.FullName, createProfileInput.Role, createProfileInput.Region, createProfileInput.Language);
        
        return await InsertIdempotentlyAsync(_profiles, profile.Id, profile.OwnerId, profile);
    }

    public async Task<LoanOffer?> CreateOfferAsync(CreateOfferInput createOfferInput)
    {
        var lender = await FindAsync<PersonProfile>(_profiles, createOfferInput.LenderId);

        if (lender is null || lender.OwnerId != createOfferInput.OwnerId || lender.Role != (ParticipantRole.Lender))
        {
            return null;
        }

        var offer = new LoanOffer(createOfferInput.Id, createOfferInput.LenderId, createOfferInput.Amount, createOfferInput.AnnualRatePercent, createOfferInput.MaximumTermMonths, createOfferInput.Region, createOfferInput.Purpose);
        return await InsertIdempotentlyAsync(_offers, offer.Id, createOfferInput.OwnerId, offer);
    }

    public async Task<LoanRequest?> CreateRequestAsync(CreateRequestInput createRequestInput)
    {
        var borrower = await FindAsync<PersonProfile>(_profiles, createRequestInput.BorrowerId);
        if (borrower is null || borrower.OwnerId != createRequestInput.OwnerId || borrower.Role != (ParticipantRole.Borrower))
        {
            return null;
        }

        var request = new LoanRequest(createRequestInput.Id, createRequestInput.BorrowerId, createRequestInput.Amount, createRequestInput.MaximumAnnualRatePercent, createRequestInput.TermMonths, createRequestInput.Region, createRequestInput.Purpose);
        return await InsertIdempotentlyAsync(_requests, request.Id, createRequestInput.OwnerId, request);
    }

    public Task<IReadOnlyList<LoanMatch>?> FindMatchesAsync(FindMatchesInput findMatchesInput)
    {
        throw new NotImplementedException();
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

    private async Task<T> InsertIdempotentlyAsync<T>(TableClient table, string id, string ownerId, T value)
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
            return value;
        }
        catch (Azure.RequestFailedException exception) when (exception.Status == 409)
        {
            var existing = await FindAsync<T>(table, id);
            if (existing is not null &&
                await table.GetEntityIfExistsAsync<TableEntity>(table.Name, id) is { HasValue: true, Value: not null } row &&
                (string)row.Value["OwnerId"] == ownerId &&
                (string)row.Value["Payload"] == payload)
            {
                return existing;
            }

            throw new InvalidOperationException("The record ID was already used for different data.", exception);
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
