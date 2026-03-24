using System.Text.Json;
using Azure.Messaging.ServiceBus;
using LastLink.Receivables.Application.Messages;
using LastLink.Receivables.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Infrastructure.Messaging;

public class AdvanceProcessingConsumer(
    ServiceBusClient client,
    ServiceBusOptions options,
    IServiceScopeFactory scopeFactory,
    ILogger<AdvanceProcessingConsumer> logger)
    : ServiceBusSessionConsumer(client, options.Queues.AdvanceProcessing, logger)
{
    protected override async Task HandleMessageAsync(
        ProcessSessionMessageEventArgs args,
        CancellationToken cancellationToken)
    {
        var message = JsonSerializer.Deserialize<AdvanceProcessingMessage>(args.Message.Body.ToString())
            ?? throw new InvalidOperationException("Mensagem inválida na fila advance-processing.");

        logger.LogInformation("Processando antecipação {AdvanceId}, SessionId: {SessionId}",
            message.AdvanceId, args.SessionId);

        using var scope = scopeFactory.CreateScope();
        var processingService = scope.ServiceProvider.GetRequiredService<IAdvanceProcessingService>();

        await processingService.ProcessAsync(message.AdvanceId, cancellationToken);
    }
}
