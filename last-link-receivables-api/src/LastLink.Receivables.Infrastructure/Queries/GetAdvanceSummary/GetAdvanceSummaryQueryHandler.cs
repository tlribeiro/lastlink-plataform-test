using System.Data;
using Dapper;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Queries.GetAdvanceSummary;
using MediatR;

namespace LastLink.Receivables.Infrastructure.Queries.GetAdvanceSummary;

public class GetAdvanceSummaryQueryHandler(IDbConnection dbConnection)
    : IRequestHandler<GetAdvanceSummaryQuery, AdvanceSummaryDto>
{
    public async Task<AdvanceSummaryDto> Handle(GetAdvanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var whereClause = request.CreatorId.HasValue
            ? """WHERE "CreatorId" = @CreatorId"""
            : "";

        var sql = $"""
            SELECT
                COUNT(*) FILTER (WHERE "Status" = 'Pending') AS PendingCount,
                COUNT(*) FILTER (WHERE "Status" = 'Approved') AS ApprovedCount,
                COUNT(*) FILTER (WHERE "Status" = 'Rejected') AS RejectedCount,
                COUNT(*) FILTER (WHERE "Status" = 'Cancelled') AS CancelledCount,
                COUNT(*) AS TotalCount,
                COALESCE(SUM("GrossAmount") FILTER (WHERE "Status" IN ('Pending', 'Approved')), 0) AS TotalGrossAmount,
                COALESCE(SUM("NetAmount") FILTER (WHERE "Status" IN ('Pending', 'Approved')), 0) AS TotalNetAmount,
                COALESCE(SUM("FeeAmount") FILTER (WHERE "Status" IN ('Pending', 'Approved')), 0) AS TotalFeeAmount
            FROM advance_requests
            {whereClause}
            """;

        return await dbConnection.QueryFirstAsync<AdvanceSummaryDto>(
            sql, new { CreatorId = request.CreatorId });
    }
}
