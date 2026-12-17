using LoanShark.Api.Entities;
using LoanShark.Api.Matching;
using Xunit;

namespace LoanShark.Api.Tests;

public class LendingMatcherTests
{
    [Fact]
    public void FindMatches_ReturnsOnlyCompatibleRequestsWithReasonCodesAndBoundedAllocations()
    {
        var lenderId = Guid.NewGuid();
        var offer = CreateOffer(lenderId, amount: 250m);
        var requests = new[]
        {
            CreateRequest(Guid.Parse("00000000-0000-0000-0000-000000000003"), amount: 100m, rate: 5m, region: "kwazulu-natal", purpose: "education"),
            CreateRequest(Guid.Parse("00000000-0000-0000-0000-000000000002"), amount: 100m, rate: 4m),
            CreateRequest(Guid.Parse("00000000-0000-0000-0000-000000000001"), amount: 100m, rate: 4m),
            CreateRequest(Guid.NewGuid(), amount: 100m, rate: 4m, purpose: "Equipment"),
            CreateRequest(Guid.NewGuid(), amount: 100m, rate: 21m),
            CreateRequest(Guid.NewGuid(), amount: 100m, rate: 10m),
            CreateRequest(Guid.NewGuid(), amount: 100m, rate: 4m, region: "Unspecified"),
            CreateRequest(Guid.NewGuid(), amount: 100m, rate: 4m, termDays: 91),
            CreateRequest(Guid.NewGuid(), amount: 100m, rate: 4m, funded: 100m),
            CreateRequest(Guid.NewGuid(), amount: 100m, rate: 4m, status: LoanStatus.Active),
            CreateRequest(lenderId, amount: 100m, rate: 4m)
        };

        var matches = LendingMatcher.FindMatches(offer, requests);

        Assert.Equal(3, matches.Count);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000001"), matches[0].LoanRequestId);
        Assert.Equal(100m, matches[0].AmountCovered);
        Assert.Equal(100m, matches[1].AmountCovered);
        Assert.Equal(50m, matches[2].AmountCovered);
        Assert.Equal(250m, matches.Sum(match => match.AmountCovered));
        Assert.Equal(
            new[] { "amount_covered", "annual_rate_within_offer", "term_within_offer", "region_match", "purpose_match" },
            matches[0].ReasonCodes);
    }

    [Fact]
    public void FindMatches_RanksByCoveredAmountThenRateThenStableIdAndReturnsAtMostFive()
    {
        var offer = CreateOffer(Guid.NewGuid(), amount: 1_000m);
        var requests = Enumerable.Range(1, 6)
            .Select(index => CreateRequest(
                Guid.Parse($"00000000-0000-0000-0000-{index:000000000000}"),
                amount: index <= 2 ? 200m : 100m,
                rate: index == 1 ? 6m : 4m))
            .ToArray();

        var matches = LendingMatcher.FindMatches(offer, requests);

        Assert.Equal(5, matches.Count);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000002"), matches[0].LoanRequestId);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000001"), matches[1].LoanRequestId);
        Assert.DoesNotContain(matches, match => match.LoanRequestId == Guid.Parse("00000000-0000-0000-0000-000000000006"));
    }

    private static LendingOffer CreateOffer(Guid lenderId, decimal amount) => new()
    {
        LenderId = lenderId,
        AmountAvailable = amount,
        MaximumAnnualInterestRate = 8m,
        MaximumTermDays = 90,
        Region = "KwaZulu-Natal",
        Purpose = "Education"
    };

    public class LoanRequest
    {
        private readonly LoanRequest _loanRequest;

        private readonly LoanRequestProvider _loanRequestProvider;
        public LoanRequest(LoanRequestProvider loanRequestProvider)
        {
            _loanRequestProvider = loanRequestProvider;

            _loanRequest = new LoanRequest(_loanRequestProvider);
        }

        public LoanRequest AddLoanRequest()
        {
            _loanRequest.Id = _loanRequestProvider.id,
            _loanRequest.BorrowerId = Guid.NewGuid(),
            _loanRequest.AmountRequested = _loanRequestProvider.amount,
            _loanRequest.AmountFunded = _loanRequestProvider.funded,
            _loanRequest.InterestRate = _loanRequestProvider.rate,
            _loanRequest.TermDays = _loanRequestProvider.termDays,
            _loanRequest.Region = _loanRequestProvider.region,
            _loanRequest.Purpose = _loanRequestProvider.purpose,
            _loanRequest.Status = _loanRequestProvider.status;

            return this;
        }

        public object TermDays { get; set; }

        public object InterestRate { get; set; }

        public object AmountFunded { get; set; }

        public object AmountRequested { get; set; }

        public object Region { get; set; }

        public object Purpose { get; set; }

        public object Status { get; set; }

        public Guid BorrowerId { get; set; }

        public object Id { get; set; }
    }

    private static LoanRequest CreateRequest(
        Guid id,
        decimal amount,
        decimal rate,
        string region = "KwaZulu-Natal",
        string purpose = "Education",
        int termDays = 60,
        decimal funded = 0m,
        LoanStatus status = LoanStatus.Pending) => new()
    {
        Id = id,
        BorrowerId = Guid.NewGuid(),
        AmountRequested = amount,
        AmountFunded = funded,
        InterestRate = rate,
        TermDays = termDays,
        Region = region,
        Purpose = purpose,
        Status = status
    };
}

internal class LoanRequestProvider
{
    public object id;
    public object amount;
}
