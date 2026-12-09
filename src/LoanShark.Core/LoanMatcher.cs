using LoanShark.Core.Entities;

namespace LoanShark.Core;

public static class LoanMatcher
{
    public static IReadOnlyList<LoanMatch> FindMatches(
        LoanRequest request,
        IEnumerable<LoanOffer> offers,
        int limit = 5)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(offers);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        if (request.Amount <= 0 || request.TermMonths <= 0 || request.MaximumAnnualRatePercent < 0)
        {
            return [];
        }

        return offers
            .Where(offer => IsEligible(request, offer))
            .Select(offer => CreateMatch(request, offer))
            .OrderByDescending(match => match.MatchedAmount)
            .ThenBy(match => match.AnnualRatePercent)
            .ThenBy(match => match.OfferId, StringComparer.Ordinal)
            .Take(limit)
            .ToArray();
    }

    private static bool IsEligible(LoanRequest request, LoanOffer offer) =>
        offer.Amount > 0 &&
        offer.AnnualRatePercent >= 0 &&
        offer.AnnualRatePercent <= LendingPolicy.MaximumAnnualRatePercent &&
        offer.MaximumTermMonths >= request.TermMonths &&
        offer.AnnualRatePercent <= request.MaximumAnnualRatePercent &&
        IsCompatible(offer.Region, request.Region, "any") &&
        IsCompatible(offer.Purpose, request.Purpose, "general");

    private static bool IsCompatible(string offered, string requested, string wildcard) =>
        string.Equals(offered.Trim(), wildcard, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(offered.Trim(), requested.Trim(), StringComparison.OrdinalIgnoreCase);

    private static LoanMatch CreateMatch(LoanRequest request, LoanOffer offer)
    {
        var reasons = new List<string>
        {
            offer.Amount >= request.Amount ? "amount-covered" : "partial-amount",
            offer.MaximumTermMonths == request.TermMonths ? "term-exact" : "term-covered",
            offer.AnnualRatePercent <= request.MaximumAnnualRatePercent ? "rate-within-limit" : "rate-exceeds-limit"
        };

        reasons.Add(string.Equals(offer.Region.Trim(), request.Region.Trim(), StringComparison.OrdinalIgnoreCase)
            ? "same-region"
            : "region-flexible");
        reasons.Add(string.Equals(offer.Purpose.Trim(), request.Purpose.Trim(), StringComparison.OrdinalIgnoreCase)
            ? "same-purpose"
            : "purpose-general");

        return new LoanMatch(
            request.Id,
            offer.Id,
            Math.Min(request.Amount, offer.Amount),
            offer.AnnualRatePercent,
            reasons);
    }
}
