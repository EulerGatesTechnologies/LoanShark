namespace PeerToPeerLending.Api.Dtos
{
    public sealed record CreateRequestInput(string Id, string BorrowerId, decimal Amount, decimal MaximumAnnualRatePercent, int TermMonths, string Region, string Purpose, string OwnerId)
    { }
}
