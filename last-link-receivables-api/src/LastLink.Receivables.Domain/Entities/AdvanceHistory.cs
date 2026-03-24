using LastLink.Receivables.Domain.Enums;

namespace LastLink.Receivables.Domain.Entities;

public class AdvanceHistory : BaseEntity
{
    public Guid AdvanceRequestId { get; init; }
    public required string Action { get; init; }
    public required string UserId { get; init; }
    public UserType UserType { get; init; }
    public string? Note { get; init; }

    public AdvanceRequest AdvanceRequest { get; set; } = null!;
}
