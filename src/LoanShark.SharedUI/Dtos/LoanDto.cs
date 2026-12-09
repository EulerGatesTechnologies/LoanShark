namespace LoanShark.SharedUI.Dtos
{
    public class LoanDto
    {
        public Guid Id { get; set; }
        public Guid BorrowerId { get; set; }
        public decimal AmountRequested { get; set; }
        public decimal AmountFunded { get; set; }
        public decimal InterestRate { get; set; }
        public int TermDays { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
