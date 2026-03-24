namespace LastLink.Receivables.Application.Services;

public interface IAdvanceProcessingService
{
    Task ProcessAsync(Guid advanceId, CancellationToken cancellationToken = default);
}
