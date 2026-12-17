using LoanShark.Api.Entities;

namespace LoanShark.Api.Matching;

// The main algorithm
public class DefaultLendingMatcher : ILendingMatcher
{
    public IReadOnlyList<LoanMatch> FindMatches(LendingOffer offer, IEnumerable<LoanRequest> requests)
    {
        var candidates = requests
            .Where(request =>
                request.Status == LoanStatus.Pending &&
                request.BorrowerId != offer.LenderId &&
                request.AmountRequested > request.AmountFunded &&
                request.InterestRate > 0 &&
                request.InterestRate <= offer.MaximumAnnualInterestRate &&
                request.InterestRate <= LendingPolicy.MaximumStatedAnnualRate &&
                request.TermDays > 0 &&
                request.TermDays <= offer.MaximumTermDays &&
                HasKnownMatchingValue(request.Region) &&
                HasKnownMatchingValue(request.Purpose) &&
                string.Equals(request.Region.Trim(), offer.Region.Trim(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(request.Purpose.Trim(), offer.Purpose.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(request => new MatchCandidate(
                request.Id,
                Math.Min(offer.AmountAvailable, request.AmountRequested - request.AmountFunded),
                request.InterestRate,
                request.TermDays,
                request.Region,
                request.Purpose))
            .OrderByDescending(candidate => candidate.PotentialAmountCovered)
            .ThenBy(candidate => candidate.InterestRate)
            .ThenBy(candidate => candidate.LoanRequestId)
            .Take(5);

        var matches = new List<LoanMatch>();
        var amountRemaining = offer.AmountAvailable;
        foreach (var candidate in candidates)
        {
            if (amountRemaining <= 0)
            {
                break;
            }

            var amountCovered = Math.Min(amountRemaining, candidate.PotentialAmountCovered);
            matches.Add(new LoanMatch(
                candidate.LoanRequestId,
                amountCovered,
                candidate.InterestRate,
                candidate.TermDays,
                candidate.Region,
                candidate.Purpose,
                new[]
                {
                    "amount_covered",
                    "annual_rate_within_offer",
                    "term_within_offer",
                    "region_match",
                    "purpose_match"
                }));
            amountRemaining -= amountCovered;
        }

        return matches;
    }

    private static bool HasKnownMatchingValue(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !string.Equals(value.Trim(), "Unspecified", StringComparison.OrdinalIgnoreCase);

    private sealed record MatchCandidate(
        Guid LoanRequestId,
        decimal PotentialAmountCovered,
        decimal InterestRate,
        int TermDays,
        string Region,
        string Purpose);
}

public interface ILendingMatcher
{
    IReadOnlyList<LoanMatch> FindMatches(LendingOffer offer, IEnumerable<LoanRequest> requests);
}

public static class LendingPolicy
{
    public const decimal MaximumStatedAnnualRate = 20m;
}

public sealed record LoanMatch(
    Guid LoanRequestId,
    decimal AmountCovered,
    decimal InterestRate,
    int TermDays,
    string Region,
    string Purpose,
    IReadOnlyList<string> ReasonCodes);
