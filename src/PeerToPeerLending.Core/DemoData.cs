namespace PeerToPeerLending.Core;

public static class DemoData
{
    public const string SampleRequestId = "sample-request";

    public static IReadOnlyList<PersonProfile> Profiles { get; } =
    [
        new("sample-lender", "local", "Thandi M.", (ParticipantRole.Lender), "Durban", "en"),
        new("sample-borrower", "local", "Sipho N.", (ParticipantRole.Borrower), "Durban", "zu")
    ];

    public static IReadOnlyList<LoanOffer> Offers { get; } =
    [
        new("sample-offer-1", "sample-lender", 5000m, 12m, 12, "Durban", "Home repairs"),
        new("sample-offer-2", "sample-lender", 2500m, 10m, 18, "Any", "General")
    ];

    public static IReadOnlyList<LoanRequest> Requests { get; } =
    [
        new(SampleRequestId, "sample-borrower", 4000m, 15m, 12, "Durban", "Home repairs")
    ];
}
