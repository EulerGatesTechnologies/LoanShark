namespace PeerToPeerLending.Core;

public enum ParticipantRole
{
    Lender,
    Borrower
}

public sealed record PersonProfile(
    string Id,
    string OwnerId,
    string FullName,
    ParticipantRole Role,
    string Region,
    string Language);

public sealed record LoanOffer(
    string Id,
    string LenderId,
    decimal Amount,
    decimal AnnualRatePercent,
    int MaximumTermMonths,
    string Region,
    string Purpose,
    string? PublicLenderName = null);

public sealed record LoanRequest(
    string Id,
    string BorrowerId,
    decimal Amount,
    decimal MaximumAnnualRatePercent,
    int TermMonths,
    string Region,
    string Purpose);

public sealed record LoanMatch(
    string RequestId,
    string OfferId,
    decimal MatchedAmount,
    decimal AnnualRatePercent,
    IReadOnlyList<string> Reasons);
