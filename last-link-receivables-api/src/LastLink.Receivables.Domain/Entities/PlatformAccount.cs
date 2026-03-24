namespace LastLink.Receivables.Domain.Entities;

public class PlatformAccount : BaseEntity
{
    public decimal Balance { get; set; }
    public string Currency { get; init; } = "BRL";
    public uint Version { get; set; }
}
