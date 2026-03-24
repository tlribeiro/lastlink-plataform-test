using LastLink.Receivables.Domain.Enums;
using MediatR;

namespace LastLink.Receivables.Application.Notifications;

public record AdvanceStatusChangedNotification(
    Guid AdvanceRequestId,
    string Action,
    string UserId,
    UserType UserType,
    string? Note = null) : INotification;
