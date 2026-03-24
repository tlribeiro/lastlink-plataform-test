namespace LastLink.Receivables.Application.DTOs;

public record CreatorBalanceDto(
    Guid CreatorId,
    string CreatorName,
    decimal AvailableBalance,
    decimal PendingBalance,
    decimal BlockedBalance,
    decimal TotalBalance,
    string Currency,
    DateTime UpdatedAt);
