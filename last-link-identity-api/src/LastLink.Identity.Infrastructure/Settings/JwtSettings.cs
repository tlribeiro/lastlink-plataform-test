namespace LastLink.Identity.Infrastructure.Settings;

public class JwtSettings
{
    public const string SectionName = "Jwt";
    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public required string SecretKey { get; init; }
    public int ExpirationInMinutes { get; init; } = 60;
}
