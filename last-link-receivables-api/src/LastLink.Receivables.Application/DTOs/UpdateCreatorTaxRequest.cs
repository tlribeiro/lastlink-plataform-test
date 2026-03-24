namespace LastLink.Receivables.Application.DTOs;

public record UpdateCreatorTaxRequest(
    decimal AdvanceFeePercentage,
    decimal SaleFeePercentage);
