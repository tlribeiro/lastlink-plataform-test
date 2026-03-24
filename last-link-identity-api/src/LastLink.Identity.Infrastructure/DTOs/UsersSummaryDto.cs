namespace LastLink.Identity.Infrastructure.DTOs;

public record UsersSummaryDto(
    long TotalUsers,
    long TotalCreators,
    long TotalAdmins);
