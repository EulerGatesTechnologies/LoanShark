namespace PeerToPeerLending.Core;

public static class DemoData
{
    public const string SampleRequestId = "sample-request";

    public static IReadOnlyList<PersonProfile> Profiles { get; } =
    [
        new PersonProfile("sample-lender", "local", "Thandi M.", ParticipantRole.Lender, "Durban", "en"),
        new PersonProfile("sample-lender-2", "local", "Ayesha K.", ParticipantRole.Lender, "Pietermaritzburg", "en"),
        new PersonProfile("sample-borrower", "local", "Sipho N.", ParticipantRole.Borrower, "Durban", "zu")
    ];

    public static IReadOnlyList<LoanOffer> Offers { get; } =
    [
        new LoanOffer("sample-offer-1", "sample-lender", 5000m, 12m, 12, "Durban", "Home repairs", "Thandi M."),
        new LoanOffer("sample-offer-2", "sample-lender-2", 2500m, 10m, 18, "Any", "General", "Ayesha K."),
        new LoanOffer("sample-offer-3", "sample-lender", 3000m, 11m, 12, "Durban", "Education", "Thandi M.")
    ];

    public static IReadOnlyList<LoanRequest> Requests { get; } =
    [
        new LoanRequest(SampleRequestId, "sample-borrower", 4000m, 15m, 12, "Durban", "Home repairs")
    ];
}
