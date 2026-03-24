using Asp.Versioning;
using LastLink.Receivables.Api.Extensions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Queries.GetBalanceSummary;
using LastLink.Receivables.Application.Queries.GetTransactions;
using LastLink.Receivables.Application.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LastLink.Receivables.Api.Controllers.V1;

[ApiVersion("1.0")]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class BalanceController(
    IBalanceService balanceService,
    IMediator mediator) : ControllerBase
{
    /// <summary>Resumo de saldo (creator: próprio, admin: plataforma).</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(BalanceSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        Guid? creatorId = User.IsCreator() ? User.GetUserId() : null;
        return Ok(await mediator.Send(new GetBalanceSummaryQuery(creatorId), cancellationToken));
    }

    /// <summary>Consulta o saldo de um creator.</summary>
    [HttpGet("{creatorId:guid}")]
    [ProducesResponseType(typeof(CreatorBalanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByCreatorId(Guid creatorId, CancellationToken cancellationToken)
    {
        if (!User.CanAccessCreator(creatorId))
            return Forbid();

        return Ok(await balanceService.GetByCreatorIdAsync(creatorId, cancellationToken));
    }

    /// <summary>Cria o saldo inicial de um creator.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CreatorBalanceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCreatorBalanceRequest request, CancellationToken cancellationToken)
    {
        var result = await balanceService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetByCreatorId), new { creatorId = result.CreatorId }, result);
    }

    /// <summary>Lista o extrato de transações de um creator.</summary>
    [HttpGet("{creatorId:guid}/transactions")]
    [ProducesResponseType(typeof(PagedResult<BalanceTransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTransactions(
        Guid creatorId,
        [FromQuery(Name = "type")] string? type,
        [FromQuery(Name = "date_from")] DateTime? dateFrom,
        [FromQuery(Name = "date_to")] DateTime? dateTo,
        [FromQuery(Name = "page")] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 10,
        [FromQuery(Name = "sort_direction")] string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        if (!User.CanAccessCreator(creatorId))
            return Forbid();

        var query = new GetTransactionsQuery(
            CreatorId: creatorId,
            Type: type,
            DateFrom: dateFrom,
            DateTo: dateTo,
            Page: page,
            PageSize: pageSize,
            SortDirection: sortDirection);

        return Ok(await mediator.Send(query, cancellationToken));
    }
}
