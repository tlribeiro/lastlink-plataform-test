using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Services;
using MediatR;

namespace LastLink.Receivables.Application.Queries.SimulateAdvance;

public class SimulateAdvanceQueryHandler(
    IAdvanceCalculationService calculationService) : IRequestHandler<SimulateAdvanceQuery, AdvanceRequestDto>
{
    public Task<AdvanceRequestDto> Handle(SimulateAdvanceQuery request, CancellationToken cancellationToken)
        => calculationService.CalculateAsync(request.CreatorId, request.Amount, cancellationToken);
}
