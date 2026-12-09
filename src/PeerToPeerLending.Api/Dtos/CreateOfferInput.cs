namespace PeerToPeerLending.Api.Dtos
{
    public sealed record CreateOfferInput(string Id, string LenderId, decimal Amount, decimal AnnualRatePercent, int MaximumTermMonths, string Region, string Purpose, string OwnerId)

    { }
}
