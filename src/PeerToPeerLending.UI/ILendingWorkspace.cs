using PeerToPeerLending.Core;

namespace PeerToPeerLending.UI;

public interface ILendingWorkspace
{
    event Action? Changed;
    IReadOnlyList<PersonProfile> Profiles { get; }
    IReadOnlyList<LoanOffer> Offers { get; }
    IReadOnlyList<LoanRequest> Requests { get; }
    int PendingCount { get; }
    bool IsOnline { get; }
    string? SyncError { get; }

    Task InitializeAsync();
    Task ClearSessionAsync();
    Task RefreshAsync();
    Task<Result<PersonProfile>> CreateProfileAsync(string fullName, ParticipantRole role, string region, string language);
    Task<Result<LoanRequest>> CreateRequestAsync(string borrowerId, decimal amount, decimal maximumAnnualRatePercent, int termMonths, string region, string purpose);
    Task<Result<LoanOffer>> CreateOfferAsync(string lenderId, decimal amount, decimal annualRatePercent, int maximumTermMonths, string region, string purpose, string? publicLenderName = null);
    Task<Result<IReadOnlyList<LoanMatch>>> FindMatchesAsync(string requestId);
    Task NotifyConnectivityChangedAsync(bool online);
}
