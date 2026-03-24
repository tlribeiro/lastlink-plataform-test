namespace LastLink.Receivables.Application.Interfaces;

public interface IServiceBusPublisher
{
    Task PublishAsync<TMessage>(
        string topicOrQueue,
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : class;

    Task PublishAsync<TMessage>(
        string topicOrQueue,
        TMessage message,
        string sessionId,
        CancellationToken cancellationToken = default)
        where TMessage : class;

    Task PublishBatchAsync<TMessage>(
        string topicOrQueue,
        IEnumerable<TMessage> messages,
        CancellationToken cancellationToken = default)
        where TMessage : class;
}
