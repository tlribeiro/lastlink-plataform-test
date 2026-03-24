namespace LastLink.Receivables.Application.DTOs;

public record BalanceTransactionDto(
    Guid Id,
    Guid CreatorId,
    string Type,
    decimal Amount,
    decimal? FeePercentage,
    decimal? FeeAmount,
    decimal? NetAmount,
    string Description,
    string? ReferenceType,
    string? ReferenceId,
    DateTime CreatedAt);
