using System.Text.Json;
using Azure.Messaging.ServiceBus;

namespace LastLink.Identity.Infrastructure.Services;

public class ServiceBusEventPublisher(ServiceBusClient client) : IEventPublisher
{
    public async Task PublishAsync<T>(string topicName, T message, string eventType, CancellationToken cancellationToken = default) where T : class
    {
        await using var sender = client.CreateSender(topicName);

        var body = JsonSerializer.Serialize(message);
        var serviceBusMessage = new ServiceBusMessage(body)
        {
            ContentType = "application/json",
            ApplicationProperties = { ["event_type"] = eventType }
        };

        await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
    }
}
