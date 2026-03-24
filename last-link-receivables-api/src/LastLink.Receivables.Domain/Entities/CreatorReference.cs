namespace LastLink.Receivables.Domain.Entities;

public class CreatorReference : BaseEntity
{
    public required string Name { get; set; }

    /// <summary>Taxa personalizada de antecipação. Null = usa padrão.</summary>
    public decimal? AdvanceFeePercentage { get; set; }

    /// <summary>Taxa personalizada de venda. Null = usa padrão.</summary>
    public decimal? SaleFeePercentage { get; set; }

    public CreatorBalance? Balance { get; set; }
    public ICollection<BalanceTransaction> Transactions { get; set; } = [];
    public ICollection<AdvanceRequest> AdvanceRequests { get; set; } = [];
}
