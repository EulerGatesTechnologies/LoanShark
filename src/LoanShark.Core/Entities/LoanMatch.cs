namespace LoanShark.Core.Entities
{
    public sealed record LoanMatch(
        Guid RequestId,
        string OfferId,
        decimal MatchedAmount,
        decimal AnnualRatePercent,
        IReadOnlyList<string> Reasons);

}
