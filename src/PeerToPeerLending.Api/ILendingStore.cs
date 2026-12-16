using PeerToPeerLending.Core;

namespace PeerToPeerLending.Api;

public interface ILendingStore
{
    Task CheckHealthAsync();
    Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(string ownerId);
    Task<IReadOnlyList<LoanOffer>> GetOffersAsync();
    Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(string ownerId);
    Task<Result<PersonProfile>> CreateProfileAsync(string ownerId, string id, string fullName, ParticipantRole role, string region, string language);
    Task<Result<LoanOffer>> CreateOfferAsync(string ownerId, string id, string lenderId, decimal amount, decimal annualRatePercent, int maximumTermMonths, string region, string purpose, string? publicLenderName = null);
    Task<Result<LoanRequest>> CreateRequestAsync(string ownerId, string id, string borrowerId, decimal amount, decimal maximumAnnualRatePercent, int termMonths, string region, string purpose);
    Task<Result<IReadOnlyList<LoanMatch>>> FindMatchesAsync(string ownerId, string requestId);
}
