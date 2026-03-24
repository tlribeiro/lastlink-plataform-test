namespace LastLink.Receivables.Infrastructure.Authentication;

public sealed class JwtConfiguration
{
    public const string SectionName = "Jwt";

    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public required string SecretKey { get; init; }
    public int ExpirationInMinutes { get; init; } = 60;
}
