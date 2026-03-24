using System.Data;
using Dapper;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Queries.GetBalanceSummary;
using MediatR;

namespace LastLink.Receivables.Infrastructure.Queries.GetBalanceSummary;

public class GetBalanceSummaryQueryHandler(IDbConnection dbConnection)
    : IRequestHandler<GetBalanceSummaryQuery, BalanceSummaryDto>
{
    public async Task<BalanceSummaryDto> Handle(GetBalanceSummaryQuery request, CancellationToken cancellationToken)
    {
        const string sqlCreator = """
            SELECT
                COALESCE("AvailableBalance", 0) AS AvailableBalance,
                COALESCE("PendingBalance", 0) AS PendingBalance,
                COALESCE("BlockedBalance", 0) AS BlockedBalance,
                COALESCE("AvailableBalance", 0) + COALESCE("PendingBalance", 0) + COALESCE("BlockedBalance", 0) AS TotalBalance
            FROM creator_balances
            WHERE "CreatorId" = @CreatorId
            """;

        const string sqlAdmin = """
            SELECT
                COALESCE(SUM("AvailableBalance"), 0) AS AvailableBalance,
                COALESCE(SUM("PendingBalance"), 0) AS PendingBalance,
                COALESCE(SUM("BlockedBalance"), 0) AS BlockedBalance,
                COALESCE(SUM("AvailableBalance"), 0) + COALESCE(SUM("PendingBalance"), 0) + COALESCE(SUM("BlockedBalance"), 0) AS TotalBalance
            FROM creator_balances
            """;

        if (request.CreatorId.HasValue)
        {
            var result = await dbConnection.QueryFirstOrDefaultAsync<BalanceSummaryDto>(
                sqlCreator, new { CreatorId = request.CreatorId.Value });

            return result ?? new BalanceSummaryDto(0, 0, 0, 0);
        }

        return await dbConnection.QueryFirstAsync<BalanceSummaryDto>(sqlAdmin);
    }
}
