using LoanShark.Core;
using LoanRequest = LoanShark.Core.Entities.LoanRequest;

namespace LoanShark.UnitTests;

public sealed class LoanMatcherTests
{
    private static readonly LoanRequest Request =
        new("request-1", "borrower-1", 4000m, 15m, 12, "Durban", "Home repairs");

    [Fact]
    public void FindMatches_ReturnsEligibleOffersWithReasonsAndPartialAmounts()
    {
        var offers = new[]
        {
            new LoanOffer("partial", "lender-1", 2500m, 10m, 18, "Any", "General"),
            new LoanOffer("full", "lender-2", 5000m, 12m, 12, "Durban", "Home repairs"),
            new LoanOffer("usurious", "lender-5", 8000m, 50m, 12, "Durban", "Home repairs"),
            new LoanOffer("too-expensive", "lender-3", 8000m, 16m, 12, "Durban", "Home repairs"),
            new LoanOffer("wrong-region", "lender-4", 8000m, 8m, 12, "Cape Town", "Home repairs")
        };

        var matches = LoanMatcher.FindMatches(Request, offers);

        Assert.Equal(["full", "partial"], matches.Select(match => match.OfferId));
        Assert.Equal(4000m, matches[0].MatchedAmount);
        Assert.Contains("same-region", matches[0].Reasons);
        Assert.Equal(2500m, matches[1].MatchedAmount);
        Assert.Contains("partial-amount", matches[1].Reasons);
        Assert.Contains("region-flexible", matches[1].Reasons);
        Assert.DoesNotContain(matches, match => match.OfferId == "usurious");
    }

    [Fact]
    public void FindMatches_IsDeterministicAndHonorsLimit()
    {
        var offers = new[]
        {
            new LoanOffer("z-offer", "lender-1", 4000m, 10m, 12, "Durban", "Home repairs"),
            new LoanOffer("a-offer", "lender-2", 4000m, 10m, 12, "Durban", "Home repairs")
        };

        var matches = LoanMatcher.FindMatches(Request, offers, limit: 1);

        Assert.Equal("a-offer", Assert.Single(matches).OfferId);
    }

    [Fact]
    public void FindMatches_RejectsInvalidRequestAndOfferConstraints()
    {
        var invalidRequest = Request with { Amount = 0 };
        var wrongPurpose = new LoanOffer("wrong-purpose", "lender-1", 5000m, 10m, 12, "Durban", "Travel");
        var shortTerm = new LoanOffer("short-term", "lender-2", 5000m, 10m, 6, "Durban", "Home repairs");

        Assert.Empty(LoanMatcher.FindMatches(invalidRequest, [wrongPurpose]));
        Assert.Empty(LoanMatcher.FindMatches(Request, [wrongPurpose, shortTerm]));
    }
}
