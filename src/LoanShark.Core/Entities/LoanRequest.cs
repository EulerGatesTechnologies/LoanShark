namespace LoanShark.Core.Entities;

public class LoanRequest(Guid id, Guid borrowerId, decimal amountRequested, decimal amountFunded, decimal interestRate, int i, string durban, string homeRepairs, int termDays, string region, string purpose)
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid BorrowerId { get; } = borrowerId;
    public decimal AmountRequested { get; } = amountRequested;
    public decimal AmountFunded { get; set; } = amountFunded;
    public decimal InterestRate { get; } = interestRate;
    public int TermDays { get;  } = termDays;
    public LoanStatus Status
    {
        get => LoanStatus.Pending;
        set => throw new NotImplementedException();
    }

    public User? Borrower { get; set; }
    public ICollection<LoanInvestment> Investments { get; set; } = new List<LoanInvestment>();
    public int Amount { get; set; }
    public int TermMonths { get; set; }
    public int MaximumAnnualRatePercent { get; set; }
    public string Region { get; set; } = region;
    public string Purpose { get; set; } = purpose;
}
