namespace LastLink.Receivables.Application.DTOs;

public record AdvanceHistoryDto(
    Guid Id,
    string Action,
    string UserId,
    string UserType,
    string? Note,
    DateTime CreatedAt);
