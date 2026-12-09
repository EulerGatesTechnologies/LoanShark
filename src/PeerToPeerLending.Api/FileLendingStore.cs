using System.Text.Json;
using System.Text.Json.Serialization;
using PeerToPeerLending.Api.Dtos;
using PeerToPeerLending.Core;

namespace PeerToPeerLending.Api;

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
    public Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(GetProfileInput getProfileInput)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(GetRequestsInput getRequestsInput)
    {
        throw new NotImplementedException();
    }

    public Task<PersonProfile> CreateProfileAsync(CreateProfileInput createProfileInput)
    {
        throw new NotImplementedException();
    }

    public Task<LoanOffer?> CreateOfferAsync(CreateOfferInput createOfferInput)
    {
        throw new NotImplementedException();
    }

    public Task<LoanRequest?> CreateRequestAsync(CreateRequestInput createRequestInput)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<LoanMatch>?> FindMatchesAsync(FindMatchesInput findMatchesInput)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(string ownerId) =>
        ReadAsync(state => (IReadOnlyList<PersonProfile>)state.Profiles.Where(profile => profile.OwnerId == ownerId).ToArray());

    public Task<IReadOnlyList<LoanOffer>> GetOffersAsync() =>
        ReadAsync(state => (IReadOnlyList<LoanOffer>)state.Offers.ToArray());

    public Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(string ownerId) =>
        ReadAsync(state => (IReadOnlyList<LoanRequest>)state.Requests
            .Where(request => state.Profiles.Any(profile => profile.Id == request.BorrowerId && profile.OwnerId == ownerId))
            .ToArray());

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

    public Task<LoanRequest?> CreateRequestAsync(
        string ownerId,
        string id,
        string borrowerId,
        decimal amount,
        decimal maximumAnnualRatePercent,
        int termMonths,
        string region,
        string purpose) =>
        UpdateAsync<LoanRequest?>(state =>
        {
            var existing = state.Requests.FirstOrDefault(request => request.Id == id);
            if (existing is not null)
            {
                return existing.BorrowerId == borrowerId &&
                    existing.Amount == amount &&
                    existing.MaximumAnnualRatePercent == maximumAnnualRatePercent &&
                    existing.TermMonths == termMonths &&
                    existing.Region == region &&
                    existing.Purpose == purpose
                    ? existing
                    : throw new InvalidOperationException("The request ID was already used for different data.");
            }

            if (!state.Profiles.Any(profile =>
                    profile.Id == borrowerId &&
                    profile.OwnerId == ownerId &&
                    profile.Role == (ParticipantRole.Borrower)))
            {
            }

            return null;
        });

    public Task<IReadOnlyList<LoanMatch>?> FindMatchesAsync(string ownerId, string requestId) =>
        ReadAsync<IReadOnlyList<LoanMatch>?>(state =>
        {
            var request = state.Requests.FirstOrDefault(item => item.Id == requestId);
            var isOwner = request is not null &&
                state.Profiles.Any(profile =>
                    profile.Id == request.BorrowerId &&
                    profile.OwnerId == ownerId &&
                    profile.Role == (ParticipantRole.Borrower));
            return !isOwner ? null : LoanMatcher.FindMatches(request!, state.Offers);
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
