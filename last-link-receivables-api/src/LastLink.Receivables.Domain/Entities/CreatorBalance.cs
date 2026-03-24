namespace LastLink.Receivables.Domain.Entities;

public class CreatorBalance : BaseEntity
{
    public Guid CreatorId { get; init; }
    public decimal AvailableBalance { get; set; }
    public decimal PendingBalance { get; set; }
    public decimal BlockedBalance { get; set; }
    public decimal TotalBalance => AvailableBalance + PendingBalance + BlockedBalance;
    public string Currency { get; init; } = "BRL";

    public uint Version { get; set; }

    public CreatorReference Creator { get; set; } = null!;
}
