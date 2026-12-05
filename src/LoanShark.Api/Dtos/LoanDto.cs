namespace LoanShark.Api.Dtos
{
    public record LoanDto(Guid Id, Guid BorrowerId, decimal AmountRequested, decimal AmountFunded, decimal InterestRate, int TermDays, string Status);
}
