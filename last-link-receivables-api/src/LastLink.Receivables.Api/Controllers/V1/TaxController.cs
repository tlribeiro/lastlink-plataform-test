using Asp.Versioning;
using LastLink.Receivables.Api.Extensions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Queries.GetCreatorTaxes;
using LastLink.Receivables.Application.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LastLink.Receivables.Api.Controllers.V1;

[ApiVersion("1.0")]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class TaxController(
    ITaxService taxService,
    IMediator mediator) : ControllerBase
{
    /// <summary>Lista as taxas de todos os creators (admin).</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedResult<CreatorTaxDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery(Name = "creator_name")] string? creatorName,
        [FromQuery(Name = "page")] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCreatorTaxesQuery(CreatorName: creatorName, Page: page, PageSize: pageSize);
        return Ok(await mediator.Send(query, cancellationToken));
    }

    /// <summary>Consulta as taxas de um creator.</summary>
    [HttpGet("{creatorId:guid}")]
    [ProducesResponseType(typeof(CreatorTaxDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByCreatorId(Guid creatorId, CancellationToken cancellationToken)
    {
        if (!User.CanAccessCreator(creatorId))
            return Forbid();

        return Ok(await taxService.GetByCreatorIdAsync(creatorId, cancellationToken));
    }

    /// <summary>Atualiza as taxas de um creator (admin).</summary>
    [HttpPut("{creatorId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CreatorTaxDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(Guid creatorId, [FromBody] UpdateCreatorTaxRequest request, CancellationToken cancellationToken)
        => Ok(await taxService.UpdateAsync(creatorId, request, cancellationToken));
}
