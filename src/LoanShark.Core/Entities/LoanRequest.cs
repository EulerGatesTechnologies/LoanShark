namespace LoanShark.Core.Entities;

public record LoanRequest(Guid Id, Guid BorrowerId, decimal AmountRequested, decimal AmountFunded, decimal InterestRate,  int TermDays)
{
    public Guid Id { get; } = Id;
    public Guid BorrowerId { get; } = BorrowerId;
    public decimal AmountRequested { get; } = AmountRequested;
    public decimal AmountFunded { get; set; } = AmountFunded;
    public decimal InterestRate { get; } = InterestRate;
    public int TermDays { get;  } = TermDays;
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
}
