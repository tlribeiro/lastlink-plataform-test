using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LastLink.Identity.Domain.Entities;
using LastLink.Identity.Domain.Enums;
using LastLink.Identity.Infrastructure.DTOs;
using LastLink.Identity.Infrastructure.Events;
using LastLink.Identity.Infrastructure.Persistence;
using LastLink.Identity.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LastLink.Identity.Infrastructure.Services;

public class AuthService(
    IdentityDbContext dbContext,
    IOptions<JwtSettings> jwtOptions,
    IEventPublisher eventPublisher,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly IdentityDbContext _dbContext = dbContext;
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;

    public async Task<UserDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var role))
            throw new InvalidOperationException("Role inválida. Use 'Creator' ou 'Admin'.");

        var emailExists = await _dbContext.Users
            .AnyAsync(u => u.Email == request.Email, cancellationToken);

        if (emailExists)
            throw new InvalidOperationException("E-mail já está em uso.");

        var user = new User
        {
            Name = request.Name,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = role
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await PublishUserCreatedEventAsync(user, cancellationToken);

        return new UserDto(user.Id, user.Name, user.Email, user.Role.ToString(), user.CreatedAt);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");

        var (token, expiresAt) = GenerateToken(user);

        return new LoginResponse(token, user.Name, user.Email, user.Role.ToString(), expiresAt);
    }

    private async Task PublishUserCreatedEventAsync(User user, CancellationToken cancellationToken)
    {
        try
        {
            var userEvent = new UserCreatedEvent(user.Id, user.Name, user.Email, user.Role.ToString(), user.CreatedAt);
            await eventPublisher.PublishAsync("user-events", userEvent, "CreatorCreated", cancellationToken);
            logger.LogInformation("Evento UserCreated publicado para {UserId} ({Role})", user.Id, user.Role);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao publicar evento UserCreated para {UserId}. O usuário foi criado mas o evento não foi publicado.", user.Id);
        }
    }

    private (string Token, DateTime ExpiresAt) GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, user.Name),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
