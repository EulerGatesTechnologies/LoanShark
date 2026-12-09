namespace LoanShark.Core.Entities
{
    public sealed record LoanOffer(
        string Id,
        string LenderId,
        decimal Amount,
        decimal AnnualRatePercent,
        int MaximumTermMonths,
        string Region,
        string Purpose);
}
