namespace LoanShark.Api.Dtos
{
    public sealed record CreateRequestDto(string Id, string BorrowerId, decimal Amount, decimal MaximumAnnualRatePercent, int TermMonths, string Region, string Purpose, string OwnerId)
    { }
}
