namespace LastLink.Receivables.Application.DTOs;

public record AdvanceRequestDto(
    Guid Id,
    Guid CreatorId,
    string? CreatorName,
    decimal GrossAmount,
    decimal FeePercentage,
    decimal FeeAmount,
    decimal NetAmount,
    string Status,
    string? RejectionReason,
    string? CancellationReason,
    DateTime? ReleasedAt,
    DateTime CreatedAt);
