using Asp.Versioning;
using LastLink.Receivables.Api.Extensions;
using LastLink.Receivables.Application.Commands.ApproveAdvance;
using LastLink.Receivables.Application.Commands.CancelAdvance;
using LastLink.Receivables.Application.Commands.CreateAdvance;
using LastLink.Receivables.Application.Commands.RejectAdvance;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Queries.GetAdvances;
using LastLink.Receivables.Application.Queries.GetAdvanceSummary;
using LastLink.Receivables.Application.Queries.SimulateAdvance;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LastLink.Receivables.Api.Controllers.V1;

[ApiVersion("1.0")]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class AdvanceController(
    IMediator mediator,
    IAdvanceHistoryRepository historyRepository) : ControllerBase
{
    /// <summary>Resumo de antecipações (creator: próprias, admin: plataforma).</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(AdvanceSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        Guid? creatorId = User.IsCreator() ? User.GetUserId() : null;
        return Ok(await mediator.Send(new GetAdvanceSummaryQuery(creatorId), cancellationToken));
    }

    /// <summary>Lista antecipações com filtros e paginação.</summary>

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdvanceRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery(Name = "creator_id")] Guid? creatorId,
        [FromQuery(Name = "status")] string? status,
        [FromQuery(Name = "amount_min")] decimal? amountMin,
        [FromQuery(Name = "amount_max")] decimal? amountMax,
        [FromQuery(Name = "date_from")] DateTime? dateFrom,
        [FromQuery(Name = "date_to")] DateTime? dateTo,
        [FromQuery(Name = "page")] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 10,
        [FromQuery(Name = "sort_by")] string sortBy = "created_at",
        [FromQuery(Name = "sort_direction")] string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        // Creator só vê as próprias antecipações
        if (User.IsCreator())
            creatorId = User.GetUserId();

        var query = new GetAdvancesQuery(
            CreatorId: creatorId,
            Status: status,
            AmountMin: amountMin,
            AmountMax: amountMax,
            DateFrom: dateFrom,
            DateTo: dateTo,
            Page: page,
            PageSize: pageSize,
            SortBy: sortBy,
            SortDirection: sortDirection);

        return Ok(await mediator.Send(query, cancellationToken));
    }

    /// <summary>Simula uma antecipação sem persistir (somente cálculo).</summary>
    [HttpGet("simulate")]
    [ProducesResponseType(typeof(AdvanceRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Simulate(
        [FromQuery(Name = "amount")] decimal amount,
        CancellationToken cancellationToken)
    {
        var creatorId = User.GetUserId();
        return Ok(await mediator.Send(new SimulateAdvanceQuery(creatorId, amount), cancellationToken));
    }

    /// <summary>Solicita uma antecipação de recebíveis.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AdvanceRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateAdvanceCommand command, CancellationToken cancellationToken)
    {
        if (!User.CanAccessCreator(command.CreatorId))
            return Forbid();

        return Ok(await mediator.Send(command, cancellationToken));
    }

    /// <summary>Cancela uma solicitação de antecipação pendente.</summary>
    [HttpPost("{advanceId:guid}/cancel")]
    [ProducesResponseType(typeof(AdvanceRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Cancel(Guid advanceId, [FromBody] CancelAdvanceRequest request, CancellationToken cancellationToken)
        => Ok(await mediator.Send(new CancelAdvanceCommand(advanceId, request.Reason), cancellationToken));

    /// <summary>Aprova uma solicitação de antecipação (admin).</summary>
    [HttpPost("{advanceId:guid}/approve")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AdvanceRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Approve(Guid advanceId, CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId().ToString();
        return Ok(await mediator.Send(new ApproveAdvanceCommand(advanceId, adminUserId), cancellationToken));
    }

    /// <summary>Recusa uma solicitação de antecipação (admin).</summary>
    [HttpPost("{advanceId:guid}/reject")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AdvanceRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Reject(Guid advanceId, [FromBody] RejectAdvanceRequest request, CancellationToken cancellationToken)
    {
        var adminUserId = User.GetUserId().ToString();
        return Ok(await mediator.Send(new RejectAdvanceCommand(advanceId, adminUserId, request.Reason), cancellationToken));
    }

    /// <summary>Lista o histórico de ações de uma solicitação.</summary>
    [HttpGet("{advanceId:guid}/histories")]
    [ProducesResponseType(typeof(IReadOnlyList<AdvanceHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistories(Guid advanceId, CancellationToken cancellationToken)
    {
        var histories = await historyRepository.GetByAdvanceRequestIdAsync(advanceId, cancellationToken);

        var result = histories.Select(h => new AdvanceHistoryDto(
            Id: h.Id,
            Action: h.Action,
            UserId: h.UserId,
            UserType: h.UserType.ToString(),
            Note: h.Note,
            CreatedAt: h.CreatedAt)).ToList();

        return Ok(result);
    }
}

public record CancelAdvanceRequest(string Reason);
public record RejectAdvanceRequest(string Reason);
