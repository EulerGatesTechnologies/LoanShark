using LoanShark.Api.Entities;
using LoanShark.Api.Matching;
using Xunit;

namespace LoanShark.IntegrationTests.LoanShark.Api.Entities;

public class DefaultLendingMatcherTests
{
    [Fact]
    public void FindMatches_ReturnsOnlyCompatibleRequestsWithReasonCodesAndBoundedAllocations()
    {
        // Act
        var lenderId = Guid.NewGuid();
        var offer = CreateOffer(lenderId, amount: 250m);
        LoanRequest[] requests =
        [
            CreateRequest(Guid.Parse("00000000-0000-0000-0000-000000000003"), amount: 100m, rate: 5m,
                region: "kwazulu-natal", purpose: "education"),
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
        ];

        var matches = new DefaultLendingMatcher()
            .FindMatches(offer, requests);

        Assert.Equal(3, matches.Count);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000001"), matches[0].LoanRequestId);
        Assert.Equal(100m, matches[0].AmountCovered);
        Assert.Equal(100m, matches[1].AmountCovered);
        Assert.Equal(50m, matches[2].AmountCovered);
        Assert.Equal(250m, matches.Sum(match => match.AmountCovered));
        Assert.Equal(
            [
                "amount_covered", "annual_rate_within_offer", "term_within_offer", "region_match", "purpose_match"
            ],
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

        var matches = new DefaultLendingMatcher()
            .FindMatches(offer, requests);

        Assert.Equal(5, matches.Count);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000002"), matches[0].LoanRequestId);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000000001"), matches[1].LoanRequestId);
        Assert.DoesNotContain(matches,
            match => match.LoanRequestId == Guid.Parse("00000000-0000-0000-0000-000000000006"));
    }

    private LendingOffer CreateOffer(Guid lenderId, decimal amount) => new()
    {
        LenderId = lenderId,
        AmountAvailable = amount,
        MaximumAnnualInterestRate = 8m,
        MaximumTermDays = 90,
        Region = "KwaZulu-Natal",
        Purpose = "Education"
    };

    private LoanRequest CreateRequest(
        Guid id,
        decimal amount,
        decimal rate,
        string region = "KwaZulu-Natal",
        string purpose = "Education",
        int termDays = 60,
        decimal funded = 0m,
        LoanStatus status = LoanStatus.Pending)
    {
        return new LoanRequest()
        {
            Id = id,
            BorrowerId = Guid.NewGuid(),
            AmountRequested = amount,
            AmountFunded = funded,
            InterestRate = rate,
            TermDays = termDays,
            Region = region,
            Purpose = purpose,
            Status = status,
        };
    }
}

   

  


