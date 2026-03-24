namespace LastLink.Receivables.Application.DTOs;

public record CreateCreatorBalanceRequest(
    Guid CreatorId,
    string CreatorName,
    decimal? AdvanceFeePercentage = null,
    decimal? SaleFeePercentage = null,
    decimal PendingBalance = 0m,
    decimal AvailableBalance = 0m,
    decimal BlockedBalance = 0m);
