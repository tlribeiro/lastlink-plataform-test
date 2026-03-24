using LastLink.Receivables.Domain.Enums;

namespace LastLink.Receivables.Domain.Entities;

public class BalanceTransaction : BaseEntity
{
    public Guid CreatorId { get; init; }
    public TransactionType Type { get; init; }
    public decimal Amount { get; init; }
    public decimal? FeePercentage { get; init; }
    public decimal? FeeAmount { get; init; }
    public decimal? NetAmount { get; init; }
    public required string Description { get; init; }
    public string? ReferenceType { get; init; }
    public string? ReferenceId { get; init; }

    public CreatorReference Creator { get; set; } = null!;
}
