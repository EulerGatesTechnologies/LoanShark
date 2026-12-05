namespace LoanShark.Api.Dtos
{
    public record CreateLoanDto(decimal Amount, decimal InterestRate, int TermDays);
}
