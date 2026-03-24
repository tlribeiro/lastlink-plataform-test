namespace LastLink.Receivables.Domain.Enums;

public enum TransactionType
{
    Sale = 1,
    Release = 2,
    Advance = 3,
    Withdrawal = 4,
    Chargeback = 5,
    ChargebackReversal = 6,
    Fee = 7
}
