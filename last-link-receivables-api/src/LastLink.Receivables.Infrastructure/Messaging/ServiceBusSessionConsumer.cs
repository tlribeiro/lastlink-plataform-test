using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Infrastructure.Messaging;

public abstract class ServiceBusSessionConsumer(
    ServiceBusClient client,
    string queueName,
    ILogger logger) : BackgroundService
{
    private ServiceBusSessionProcessor? _processor;

    protected abstract Task HandleMessageAsync(
        ProcessSessionMessageEventArgs args,
        CancellationToken cancellationToken);

    protected virtual Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        logger.LogError(
            args.Exception,
            "Erro no Service Bus (session). Source: {Source}, Entity: {EntityPath}",
            args.ErrorSource,
            args.EntityPath);

        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = client.CreateSessionProcessor(queueName, new ServiceBusSessionProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentSessions = 1,
            MaxConcurrentCallsPerSession = 1
        });

        _processor.ProcessMessageAsync += async args =>
        {
            try
            {
                await HandleMessageAsync(args, stoppingToken);
                await args.CompleteMessageAsync(args.Message, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro ao processar mensagem. SessionId: {SessionId}, MessageId: {MessageId}",
                    args.SessionId, args.Message.MessageId);
                await args.AbandonMessageAsync(args.Message, cancellationToken: stoppingToken);
            }
        };

        _processor.ProcessErrorAsync += HandleErrorAsync;

        logger.LogInformation("Iniciando consumer Service Bus (session) para {Queue}", queueName);

        try
        {
            await _processor.StartProcessingAsync(stoppingToken);
            logger.LogInformation("Consumer Service Bus (session) iniciado com sucesso para {Queue}", queueName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao iniciar consumer Service Bus (session) para {Queue}", queueName);
            return;
        }

        await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        logger.LogInformation("Parando consumer Service Bus (session) para {Queue}", queueName);

        await _processor.StopProcessingAsync();
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
        {
            await _processor.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }
}
