namespace LoanShark.Api.Entities;

public class LendingOffer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LenderId { get; set; }
    public decimal AmountAvailable { get; set; }
    public decimal MaximumAnnualInterestRate { get; set; }
    public int MaximumTermDays { get; set; }
    public string Region { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? Lender { get; set; }
}
