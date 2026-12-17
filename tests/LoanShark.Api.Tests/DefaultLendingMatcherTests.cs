using LoanShark.Api.Entities;
using LoanShark.Api.Matching;
using OpenTelemetry.Trace;
using Xunit;

namespace LoanShark.Api.Tests;

public class DefaultLendingMatcherTests
{
    [Fact]
    public void FindMatches_ReturnsOnlyCompatibleRequestsWithReasonCodesAndBoundedAllocations()
    {
        var lenderId = Guid.NewGuid();
        var offer = CreateOffer(lenderId, amount: 250m);
        LoanRequest[] requests = new[]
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

        var matches = DefaultLendingMatcher.FindMatches(offer, requests);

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

        var matches = DefaultLendingMatcher.FindMatches(offer, requests);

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
        private readonly ILoanRequestBuilder? _loanRequestBuilder;
        private readonly ILoanRequestProvider _loanRequestProvider;
        public LoanRequest(ILoanRequestBuilder loanRequestBuilder, ILoanRequestProvider loanRequestProvider)
        {
            _loanRequestBuilder = loanRequestBuilder;

            _loanRequestProvider = loanRequestProvider;
        }

        public LoanRequest AddLoanRequest
        {
            _loanRequestBuilder.AddLoanRequestProvider(_loanRequestProvider)
         

            return this;
        }

        public int TermDays { get; set; }

        public decimal InterestRate { get; set; }

        public decimal AmountFunded { get; set; }

        public decimal AmountRequested { get; set; }

        public Enum Region  
        {
            get; set;
        }

        
      
        public string Purpose { get; set; }

        public Enum Status { get; set; }

        public Guid BorrowerId { get; set; }

        public Guid Id { get; set; }
    }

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
        Id = id;
        BorrowerId = Guid.NewGuid();
        AmountRequested = amount;
        AmountFunded = funded;
        InterestRate = rate;
        TermDays = termDays;
        Region = region;
        Purpose = purpose;
        Status = status;
    };

    public  LoanStatus Status { get; set; }

    public  string Purpose { get; set; }

    public  string Region { get; set; }

    public  int TermDays { get; set; }

    public static decimal InterestRate { get; set; }

    public static decimal AmountFunded { get; set; }

    public  decimal AmountRequested { get; set; }

    public  Guid BorrowerId { get; set; }

    public  Guid Id { get; set; }
}

public interface ILoanRequestBuilder
{
    LoanRequest Build();
}

public interface ILoanRequestProvider
{
}

public class LoanRequestBuilder
{
}

internal class LoanRequestProvider
{
    public object id;
    public object amount;
    public object funded;
    public object rate;
    public object termDays;
    public object region;
    public object purpose;
    public object status;
}
