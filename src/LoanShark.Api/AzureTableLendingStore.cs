using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Identity;
using LoanShark.Api.Dtos;
using LoanShark.Interfaces;

namespace LoanShark.Api;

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

    public async Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(GetProfileDto getProfileDto) =>
        await QueryAsync<PersonProfile>(_profiles, getProfileDto.OwnerId);

    public Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(GetRequestsDto getRequestsDto)
    {
        throw new NotImplementedException();
    }

    public async Task<IReadOnlyList<LoanOffer>> GetOffersAsync() => await QueryAsync<LoanOffer>(_offers);
    
    public async Task<PersonProfile> CreateProfileAsync(CreateProfileDto createProfileDto)
    {
        var profile = new PersonProfile(createProfileDto.Id, createProfileDto.OwnerId, createProfileDto.FullName, createProfileDto.Role, createProfileDto.Region, createProfileDto.Language);
        
        return await InsertIdempotentlyAsync(_profiles, profile.Id, profile.OwnerId, profile);
    }

    public async Task<LoanOffer?> CreateOfferAsync(CreateOfferDto createOfferDto)
    {
        var lender = await FindAsync<PersonProfile>(_profiles, createOfferDto.LenderId);

        if (lender is null || lender.OwnerId != createOfferDto.OwnerId || lender.Role != (ParticipantRole.Lender))
        {
            return null;
        }

        var offer = new LoanOffer(createOfferDto.Id, createOfferDto.LenderId, createOfferDto.Amount, createOfferDto.AnnualRatePercent, createOfferDto.MaximumTermMonths, createOfferDto.Region, createOfferDto.Purpose);
        return await InsertIdempotentlyAsync(_offers, offer.Id, createOfferDto.OwnerId, offer);
    }

    public async Task<LoanRequest?> CreateRequestAsync(CreateRequestDto createRequestDto)
    {
        var borrower = await FindAsync<PersonProfile>(_profiles, createRequestDto.BorrowerId);
        if (borrower is null || borrower.OwnerId != createRequestDto.OwnerId || borrower.Role != (ParticipantRole.Borrower))
        {
            return null;
        }

        var request = new LoanRequest(createRequestDto.Id, createRequestDto.BorrowerId, createRequestDto.Amount, createRequestDto.MaximumAnnualRatePercent, createRequestDto.TermMonths, createRequestDto.Region, createRequestDto.Purpose);
        return await InsertIdempotentlyAsync(_requests, request.Id, createRequestDto.OwnerId, request);
    }

    public Task<IReadOnlyList<LoanMatch>?> FindMatchesAsync(FindMatchesDto findMatchesDto)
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
