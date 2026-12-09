using LoanShark.Api;
using LoanShark.Core.Entities;

namespace LoanShark.UnitTests;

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
            var lender = Assert.Single(ownProfiles, profile => profile.Role == ParticipantRole.Lender);
            var request = Assert.Single(await store.GetRequestsAsync("local"));

            Assert.Empty(await store.GetProfilesAsync("other-user"));
            Assert.Empty(await store.GetRequestsAsync("other-user"));
            Assert.Null(await store.CreateOfferAsync("other-user", "retryable-offer", lender.Id, 1000, 5, 6, "Durban", "General"));
            Assert.Null(await store.CreateRequestAsync("other-user", "retryable-request", request.BorrowerId, 1000, 5, 6, "Durban", "General"));
            Assert.Null(await store.FindMatchesAsync("other-user", request.Id));
            Assert.NotNull(await store.FindMatchesAsync("local", request.Id));

            var firstWrite = await store.CreateProfileAsync("local", "retryable-profile", "Alex", ParticipantRole.Borrower, "Durban", "en");
            var retryWrite = await store.CreateProfileAsync("local", "retryable-profile", "Alex", ParticipantRole.Borrower, "Durban", "en");
            Assert.Equal(firstWrite, retryWrite);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                store.CreateProfileAsync("local", "retryable-profile", "Different", ParticipantRole.Borrower, "Durban", "en"));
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
