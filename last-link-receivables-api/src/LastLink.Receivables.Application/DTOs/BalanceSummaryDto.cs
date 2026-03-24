namespace LastLink.Receivables.Application.DTOs;

public record BalanceSummaryDto(
    decimal AvailableBalance,
    decimal PendingBalance,
    decimal BlockedBalance,
    decimal TotalBalance);
