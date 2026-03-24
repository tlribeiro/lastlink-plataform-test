using System.Text.Json;
using Azure.Messaging.ServiceBus;
using LastLink.Receivables.Application.Interfaces;

namespace LastLink.Receivables.Infrastructure.Messaging;

public sealed class ServiceBusPublisher(ServiceBusClient client) : IServiceBusPublisher, IAsyncDisposable
{
    private readonly ServiceBusClient _client = client;

    public async Task PublishAsync<T>(
        string topicOrQueue,
        T message,
        CancellationToken cancellationToken = default) where T : class
    {
        await using var sender = _client.CreateSender(topicOrQueue);

        var body = JsonSerializer.Serialize(message);
        var serviceBusMessage = new ServiceBusMessage(body)
        {
            ContentType = "application/json"
        };

        await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
    }

    public async Task PublishAsync<T>(
        string topicOrQueue,
        T message,
        string sessionId,
        CancellationToken cancellationToken = default) where T : class
    {
        await using var sender = _client.CreateSender(topicOrQueue);

        var body = JsonSerializer.Serialize(message);
        var serviceBusMessage = new ServiceBusMessage(body)
        {
            ContentType = "application/json",
            SessionId = sessionId
        };

        await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
    }

    public async Task PublishBatchAsync<T>(
        string topicOrQueue,
        IEnumerable<T> messages,
        CancellationToken cancellationToken = default) where T : class
    {
        await using var sender = _client.CreateSender(topicOrQueue);

        using var batch = await sender.CreateMessageBatchAsync(cancellationToken);

        foreach (var message in messages)
        {
            var body = JsonSerializer.Serialize(message);
            var serviceBusMessage = new ServiceBusMessage(body)
            {
                ContentType = "application/json"
            };

            if (!batch.TryAddMessage(serviceBusMessage))
            {
                throw new InvalidOperationException(
                    $"Message is too large to fit in the batch. Topic/Queue: {topicOrQueue}");
            }
        }

        await sender.SendMessagesAsync(batch, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
    }
}
