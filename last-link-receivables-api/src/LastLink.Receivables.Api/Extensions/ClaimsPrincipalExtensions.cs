using System.Security.Claims;

namespace LastLink.Receivables.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? user.FindFirst("sub")?.Value;

        return Guid.TryParse(sub, out var userId) ? userId : Guid.Empty;
    }

    public static string GetUserRole(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Role)?.Value ?? "";
    }

    public static bool IsAdmin(this ClaimsPrincipal user)
    {
        return user.GetUserRole().Equals("Admin", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsCreator(this ClaimsPrincipal user)
    {
        return user.GetUserRole().Equals("Creator", StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanAccessCreator(this ClaimsPrincipal user, Guid creatorId)
    {
        if (user.IsAdmin()) return true;
        return user.GetUserId() == creatorId;
    }
}
