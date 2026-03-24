using System.Data;
using Dapper;
using LastLink.Identity.Infrastructure.DTOs;

namespace LastLink.Identity.Infrastructure.Services;

public class UserQueryService(IDbConnection dbConnection) : IUserQueryService
{
    private const int MaxPageSize = 100;

    public async Task<PagedResult<UserDto>> GetPagedAsync(
        string? role = null,
        string? name = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        page = Math.Max(page, 1);

        var where = "WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(role))
            where += @" AND ""Role"" = @Role";
        if (!string.IsNullOrWhiteSpace(name))
            where += @" AND ""Name"" ILIKE '%' || @Name || '%'";

        var countSql = $@"SELECT COUNT(*) FROM users {where}";
        var totalCount = await dbConnection.ExecuteScalarAsync<long>(countSql, new { Role = role, Name = name });

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var sql = $@"
            SELECT ""Id"", ""Name"", ""Email"", ""Role"", ""CreatedAt"", ""UpdatedAt""
            FROM users
            {where}
            ORDER BY ""CreatedAt"" DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

        var items = (await dbConnection.QueryAsync<UserRow>(sql, new
        {
            Role = role,
            Name = name,
            Offset = (page - 1) * pageSize,
            PageSize = pageSize
        })).Select(r => new UserDto(r.Id, r.Name, r.Email, r.Role, r.CreatedAt, r.UpdatedAt)).ToList();

        return new PagedResult<UserDto>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT ""Id"", ""Name"", ""Email"", ""Role"", ""CreatedAt"", ""UpdatedAt""
            FROM users
            WHERE ""Id"" = @Id";

        var row = await dbConnection.QueryFirstOrDefaultAsync<UserRow>(sql, new { Id = id });
        return row is null ? null : new UserDto(row.Id, row.Name, row.Email, row.Role, row.CreatedAt, row.UpdatedAt);
    }

    private record UserRow(Guid Id, string Name, string Email, string Role, DateTime CreatedAt, DateTime? UpdatedAt = null);
}
