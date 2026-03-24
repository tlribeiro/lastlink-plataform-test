using LastLink.Receivables.Domain.Enums;

namespace LastLink.Receivables.Domain.Entities;

public class AdvanceRequest : BaseEntity
{
    public Guid CreatorId { get; init; }
    public decimal GrossAmount { get; init; }
    public decimal FeePercentage { get; init; }
    public decimal FeeAmount { get; init; }
    public decimal NetAmount { get; init; }
    public AdvanceStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? ReleasedAt { get; set; }

    public CreatorReference Creator { get; set; } = null!;
    public ICollection<AdvanceHistory> Histories { get; set; } = [];
}
