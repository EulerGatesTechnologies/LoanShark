namespace LoanShark.Api.Dtos
{
    public record TransactionDto(Guid Id, decimal Amount, string Type, DateTime Timestamp, string Direction);
}
