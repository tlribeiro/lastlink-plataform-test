namespace LastLink.Receivables.Application.DTOs;

public record CreatorTaxDto(
    Guid CreatorId,
    string CreatorName,
    decimal AdvanceFeePercentage,
    decimal SaleFeePercentage);
