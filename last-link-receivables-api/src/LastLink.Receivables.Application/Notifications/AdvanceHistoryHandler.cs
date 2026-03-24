using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Application.Notifications;

public class AdvanceHistoryHandler(
    IAdvanceHistoryRepository historyRepository,
    ILogger<AdvanceHistoryHandler> logger) : INotificationHandler<AdvanceStatusChangedNotification>
{
    public async Task Handle(AdvanceStatusChangedNotification notification, CancellationToken cancellationToken)
    {
        var history = new AdvanceHistory
        {
            AdvanceRequestId = notification.AdvanceRequestId,
            Action = notification.Action,
            UserId = notification.UserId,
            UserType = notification.UserType,
            Note = notification.Note
        };

        await historyRepository.AddAsync(history, cancellationToken);
        await historyRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Histórico registrado: {Action} para antecipação {AdvanceId} por {UserType} {UserId}",
            notification.Action, notification.AdvanceRequestId, notification.UserType, notification.UserId);
    }
}
