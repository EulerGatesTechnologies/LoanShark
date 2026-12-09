namespace LoanShark.Api.Dtos
{
    public sealed record CreateOfferDto(string Id, string LenderId, decimal Amount, decimal AnnualRatePercent, int MaximumTermMonths, string Region, string Purpose, string OwnerId)

    { }
}
