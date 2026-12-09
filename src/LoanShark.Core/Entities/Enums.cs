namespace LoanShark.Core.Entities;

public enum LoanStatus { Pending, FullyFunded, Active, Repaid, Defaulted }
public enum TransactionType { Deposit, Withdrawal, LoanFunding, Repayment, PlatformFee }

public enum ParticipantRole
{
    None = 0x0,
    Lender = 0x1,
    Borrower = 0x2
}