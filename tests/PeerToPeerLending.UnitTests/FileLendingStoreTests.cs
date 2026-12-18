using PeerToPeerLending.Api;
using PeerToPeerLending.Core;

namespace PeerToPeerLending.Tests;

public sealed class FileLendingStoreTests
{
    [Fact]
    public async Task Store_RestrictsProfilesOffersRequestsAndMatchesToProfileOwner()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"ptpl-tests-{Guid.NewGuid():N}");
        var store = new FileLendingStore(Path.Combine(directory, "lending.json"));

        try
        {
            var ownProfiles = await store.GetProfilesAsync("local");
            var lender = Assert.Single(ownProfiles, profile => profile.Id == "sample-lender");
            var request = Assert.Single(await store.GetRequestsAsync("local"));

            Assert.Empty(await store.GetProfilesAsync("other-user"));
            Assert.Empty(await store.GetRequestsAsync("other-user"));
            Assert.False((await store.CreateOfferAsync("other-user", "retryable-offer", lender.Id, 1000, 5, 6, "Durban", "General")).IsSuccess);
            Assert.False((await store.CreateRequestAsync("other-user", "retryable-request", request.BorrowerId, 1000, 5, 6, "Durban", "General")).IsSuccess);
            Assert.False((await store.FindMatchesAsync("other-user", request.Id)).IsSuccess);
            Assert.True((await store.FindMatchesAsync("local", request.Id)).IsSuccess);

            var firstWrite = await store.CreateProfileAsync("local", "retryable-profile", "Alex", ParticipantRole.Borrower, "Durban", "en");
            var retryWrite = await store.CreateProfileAsync("local", "retryable-profile", "Alex", ParticipantRole.Borrower, "Durban", "en");
            Assert.True(firstWrite.IsSuccess);
            Assert.Equal(firstWrite.Value, retryWrite.Value);
            var conflict = await store.CreateProfileAsync("local", "retryable-profile", "Different", ParticipantRole.Borrower, "Durban", "en");
            Assert.False(conflict.IsSuccess);
            Assert.Equal(ResultErrorKind.Conflict, conflict.Error!.Kind);

            var offer = await store.CreateOfferAsync("local", "retryable-offer", lender.Id, 1000, 5, 6, "Durban", "General", "Alex L.");
            Assert.True(offer.IsSuccess);
            Assert.Equal("Alex L.", offer.Value!.PublicLenderName);
            var sameOfferRetry = await store.CreateOfferAsync("local", "retryable-offer", lender.Id, 1000, 5, 6, "Durban", "General", "Alex L.");
            Assert.True(sameOfferRetry.IsSuccess);
            var differentNameRetry = await store.CreateOfferAsync("local", "retryable-offer", lender.Id, 1000, 5, 6, "Durban", "General", "Different name");
            Assert.False(differentNameRetry.IsSuccess);
            var foreignRetry = await store.CreateOfferAsync("other-user", "retryable-offer", lender.Id, 1000, 5, 6, "Durban", "General", "Alex L.");
            Assert.False(foreignRetry.IsSuccess);
            var privateOffer = await store.CreateOfferAsync("local", "private-offer", lender.Id, 1000, 5, 6, "Durban", "General");
            Assert.True(privateOffer.IsSuccess);
            Assert.Null(privateOffer.Value!.PublicLenderName);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
