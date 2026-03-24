using System.Data;
using Dapper;
using LastLink.Identity.Infrastructure.DTOs;

namespace LastLink.Identity.Infrastructure.Services;

public class UserSummaryService(IDbConnection dbConnection) : IUserSummaryService
{
    public async Task<UsersSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                COUNT(*) AS TotalUsers,
                COUNT(*) FILTER (WHERE "Role" = 'Creator') AS TotalCreators,
                COUNT(*) FILTER (WHERE "Role" = 'Admin') AS TotalAdmins
            FROM users
            """;

        return await dbConnection.QueryFirstAsync<UsersSummaryDto>(sql);
    }
}
