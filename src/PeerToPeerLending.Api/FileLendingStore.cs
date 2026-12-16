using System.Text.Json;
using System.Text.Json.Serialization;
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

    public Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(string ownerId) =>
        ReadAsync(state => (IReadOnlyList<PersonProfile>)state.Profiles.Where(profile => profile.OwnerId == ownerId).ToArray());

    public Task<IReadOnlyList<LoanOffer>> GetOffersAsync() =>
        ReadAsync(state => (IReadOnlyList<LoanOffer>)state.Offers.ToArray());

    public Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(string ownerId) =>
        ReadAsync(state => (IReadOnlyList<LoanRequest>)state.Requests
            .Where(request => state.Profiles.Any(profile => profile.Id == request.BorrowerId && profile.OwnerId == ownerId))
            .ToArray());

    public Task<Result<PersonProfile>> CreateProfileAsync(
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
                    existing.Role == role &&
                    existing.Region == region &&
                    existing.Language == language
                    ? Result<PersonProfile>.Success(existing)
                    : Result<PersonProfile>.Failure(ResultErrorKind.Conflict, "The profile ID was already used for different data.");
            }

            var profile = new PersonProfile(id, ownerId, fullName, role, region, language);
            state.Profiles.Add(profile);
            return Result<PersonProfile>.Success(profile);
        });

    public Task<Result<LoanOffer>> CreateOfferAsync(
        string ownerId,
        string id,
        string lenderId,
        decimal amount,
        decimal annualRatePercent,
        int maximumTermMonths,
        string region,
        string purpose,
        string? publicLenderName = null) =>
        UpdateAsync(state =>
        {
            if (!state.Profiles.Any(profile =>
                    profile.Id == lenderId &&
                    profile.OwnerId == ownerId &&
                    profile.Role == ParticipantRole.Lender))
            {
                return Result<LoanOffer>.Failure(ResultErrorKind.Validation, "A registered lender profile that you own is required before publishing an offer.");
            }

            var existing = state.Offers.FirstOrDefault(offer => offer.Id == id);
            if (existing is not null)
            {
                return existing.LenderId == lenderId &&
                    existing.Amount == amount &&
                    existing.AnnualRatePercent == annualRatePercent &&
                    existing.MaximumTermMonths == maximumTermMonths &&
                    existing.Region == region &&
                    existing.Purpose == purpose &&
                    existing.PublicLenderName == publicLenderName
                    ? Result<LoanOffer>.Success(existing)
                    : Result<LoanOffer>.Failure(ResultErrorKind.Conflict, "The offer ID was already used for different data.");
            }

            var offer = new LoanOffer(id, lenderId, amount, annualRatePercent, maximumTermMonths, region, purpose, publicLenderName);
            state.Offers.Add(offer);
            return Result<LoanOffer>.Success(offer);
        });

    public Task<Result<LoanRequest>> CreateRequestAsync(
        string ownerId,
        string id,
        string borrowerId,
        decimal amount,
        decimal maximumAnnualRatePercent,
        int termMonths,
        string region,
        string purpose) =>
        UpdateAsync(state =>
        {
            if (!state.Profiles.Any(profile =>
                    profile.Id == borrowerId &&
                    profile.OwnerId == ownerId &&
                    profile.Role == ParticipantRole.Borrower))
            {
                return Result<LoanRequest>.Failure(ResultErrorKind.Validation, "A registered borrower profile that you own is required before publishing a request.");
            }

            var existing = state.Requests.FirstOrDefault(request => request.Id == id);
            if (existing is not null)
            {
                return existing.BorrowerId == borrowerId &&
                    existing.Amount == amount &&
                    existing.MaximumAnnualRatePercent == maximumAnnualRatePercent &&
                    existing.TermMonths == termMonths &&
                    existing.Region == region &&
                    existing.Purpose == purpose
                    ? Result<LoanRequest>.Success(existing)
                    : Result<LoanRequest>.Failure(ResultErrorKind.Conflict, "The request ID was already used for different data.");
            }

            var request = new LoanRequest(id, borrowerId, amount, maximumAnnualRatePercent, termMonths, region, purpose);
            state.Requests.Add(request);
            return Result<LoanRequest>.Success(request);
        });

    public Task<Result<IReadOnlyList<LoanMatch>>> FindMatchesAsync(string ownerId, string requestId) =>
        ReadAsync(state =>
        {
            var request = state.Requests.FirstOrDefault(item => item.Id == requestId);
            var isOwner = request is not null &&
                state.Profiles.Any(profile =>
                    profile.Id == request.BorrowerId &&
                    profile.OwnerId == ownerId &&
                    profile.Role == ParticipantRole.Borrower);
            return !isOwner
                ? Result<IReadOnlyList<LoanMatch>>.Failure(ResultErrorKind.NotFound, "No request exists with that ID.")
                : Result<IReadOnlyList<LoanMatch>>.Success(LoanMatcher.FindMatches(request!, state.Offers));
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
