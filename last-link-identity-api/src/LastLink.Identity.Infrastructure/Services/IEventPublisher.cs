namespace LastLink.Identity.Infrastructure.Services;

public interface IEventPublisher
{
    Task PublishAsync<T>(string topicName, T message, string eventType, CancellationToken cancellationToken = default) where T : class;
}
