using System.Linq.Expressions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Domain.Constants;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;

namespace LastLink.Receivables.Application.Queries.GetCreatorTaxes;

public class GetCreatorTaxesQueryHandler(
    ICreatorReferenceRepository creatorRepository) : IRequestHandler<GetCreatorTaxesQuery, PagedResult<CreatorTaxDto>>
{
    private const int MaxPageSize = 100;

    public async Task<PagedResult<CreatorTaxDto>> Handle(GetCreatorTaxesQuery request, CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
        var page = Math.Max(request.Page, 1);

        Expression<Func<CreatorReference, bool>>? predicate = null;
        if (!string.IsNullOrWhiteSpace(request.CreatorName))
            predicate = c => c.Name.Contains(request.CreatorName);

        var allCreators = predicate is not null
            ? await creatorRepository.FindAsync(predicate, cancellationToken)
            : await creatorRepository.GetAllAsync(cancellationToken);

        var totalCount = allCreators.Count;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = allCreators
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CreatorTaxDto(
                CreatorId: c.Id,
                CreatorName: c.Name,
                AdvanceFeePercentage: c.AdvanceFeePercentage ?? DefaultFees.AdvancePercentage,
                SaleFeePercentage: c.SaleFeePercentage ?? DefaultFees.SalePercentage))
            .ToList();

        return new PagedResult<CreatorTaxDto>(items, page, pageSize, totalCount, totalPages);
    }
}
