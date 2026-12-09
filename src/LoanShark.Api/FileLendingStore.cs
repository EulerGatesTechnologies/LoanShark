using System.Text.Json;
using System.Text.Json.Serialization;
using LoanShark.Core;
using LoanShark.Core.Entities;
using LoanShark.Interfaces;

namespace LoanShark.Api;

public sealed class FileLendingStore(string filePath) : ILendingStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    static FileLendingStore()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    }

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _filePath = Path.GetFullPath(filePath);
    private LendingState? _state;

    public async Task CheckHealthAsync() => _ = await ReadAsync(_ => true);
    
    public Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(string ownerId) =>
        ReadAsync(state => (IReadOnlyList<PersonProfile>)state.Profiles.Where(profile => profile.OwnerId == ownerId).ToArray());

    public Task<PersonProfile> CreateProfileAsync(
        string ownerId,
        string id,
        string fullName,
        ParticipantRole role,
        string region,
        string language) =>
        UpdateAsync(state =>
        {
            var existing = state.Profiles.FirstOrDefault(profile => profile.Id == id);
            if (existing is not null)
            {
                return existing.OwnerId == ownerId &&
                    existing.FullName == fullName &&
                    existing.Role == (role) &&
                    existing.Region == region &&
                    existing.Language == language
                    ? existing
                    : throw new InvalidOperationException("The profile ID was already used for different data.");
            }

            var profile = new PersonProfile(id, ownerId, fullName, role, region, language);
            state.Profiles.Add(profile);
            return profile;
        });

    public Task<LoanOffer?> CreateOfferAsync(
        string ownerId,
        string id,
        string lenderId,
        decimal amount,
        decimal annualRatePercent,
        int maximumTermMonths,
        string region,
        string purpose) =>
        UpdateAsync<LoanOffer?>(state =>
        {
            var existing = state.Offers.FirstOrDefault(offer => offer.Id == id);
            if (existing is not null)
            {
                return existing.LenderId == lenderId &&
                    existing.Amount == amount &&
                    existing.AnnualRatePercent == annualRatePercent &&
                    existing.MaximumTermMonths == maximumTermMonths &&
                    existing.Region == region &&
                    existing.Purpose == purpose
                    ? existing
                    : throw new InvalidOperationException("The offer ID was already used for different data.");
            }

            if (!state.Profiles.Any(profile =>
                    profile.Id == lenderId &&
                    profile.OwnerId == ownerId &&
                    profile.Role == ParticipantRole.Lender))
            {
                return null;
            }

            return null;
        });

    
    private async Task<T> ReadAsync<T>(Func<LendingState, T> read)
    {
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            return read(_state!);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<T> UpdateAsync<T>(Func<LendingState, T> update)
    {
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            var result = update(_state!);
            await SaveAsync(_state!);
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureLoadedAsync()
    {
        if (_state is not null)
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        if (File.Exists(_filePath))
        {
            await using var stream = File.OpenRead(_filePath);
            _state = await JsonSerializer.DeserializeAsync<LendingState>(stream, JsonOptions)
                ?? throw new InvalidDataException($"The lending data file '{_filePath}' is empty or invalid.");
            return;
        }

        _state = LendingState.CreateSample();
        await SaveAsync(_state);
    }

    private async Task SaveAsync(LendingState state)
    {
        var temporaryPath = $"{_filePath}.tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, state, JsonOptions);
        }

        File.Move(temporaryPath, _filePath, overwrite: true);
    }
}

public sealed class LendingState
{
    public List<PersonProfile> Profiles { get; set; } = [];
    public List<LoanOffer> Offers { get; set; } = [];
    public List<LoanRequest> Requests { get; set; } = [];

    public static LendingState CreateSample()
    {
        return new LendingState
        {
            Profiles = DemoData.Profiles.ToList(),
            Offers = DemoData.Offers.ToList(),
            Requests = DemoData.Requests.ToList()
        };
    }
}
