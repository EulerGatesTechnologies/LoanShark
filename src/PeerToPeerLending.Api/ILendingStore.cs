using PeerToPeerLending.Api.Dtos;
using PeerToPeerLending.Core;

namespace PeerToPeerLending.Api;

public interface ILendingStore
{
    Task CheckHealthAsync();
    Task<IReadOnlyList<PersonProfile>> GetProfilesAsync(GetProfileInput getProfileInput);
    Task<IReadOnlyList<LoanOffer>> GetOffersAsync();
    Task<IReadOnlyList<LoanRequest>> GetRequestsAsync(GetRequestsInput getRequestsInput);
    Task<PersonProfile> CreateProfileAsync(CreateProfileInput createProfileInput);
    Task<LoanOffer?> CreateOfferAsync(CreateOfferInput createOfferInput);
    Task<LoanRequest?> CreateRequestAsync(CreateRequestInput createRequestInput);
    Task<IReadOnlyList<LoanMatch>?> FindMatchesAsync(FindMatchesInput findMatchesInput);
    
}