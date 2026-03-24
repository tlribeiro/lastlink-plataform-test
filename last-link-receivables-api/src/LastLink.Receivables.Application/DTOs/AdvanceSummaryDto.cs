namespace LastLink.Receivables.Application.DTOs;

public record AdvanceSummaryDto(
    long PendingCount,
    long ApprovedCount,
    long RejectedCount,
    long CancelledCount,
    long TotalCount,
    decimal TotalGrossAmount,
    decimal TotalNetAmount,
    decimal TotalFeeAmount);
