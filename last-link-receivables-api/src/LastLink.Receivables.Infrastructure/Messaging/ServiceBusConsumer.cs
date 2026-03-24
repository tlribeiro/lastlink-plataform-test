using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Infrastructure.Messaging;

public abstract class ServiceBusConsumer(
    ServiceBusClient client,
    string queueOrTopic,
    ILogger logger,
    string? subscriptionName = null) : BackgroundService
{
    private ServiceBusProcessor? _processor;

    protected abstract Task HandleMessageAsync(
        ProcessMessageEventArgs args,
        CancellationToken cancellationToken);

    protected virtual Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        logger.LogError(
            args.Exception,
            "Erro no Service Bus. Source: {Source}, Entity: {EntityPath}",
            args.ErrorSource,
            args.EntityPath);

        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = subscriptionName is not null
            ? client.CreateProcessor(queueOrTopic, subscriptionName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1
            })
            : client.CreateProcessor(queueOrTopic, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1
            });

        _processor.ProcessMessageAsync += async args =>
        {
            await HandleMessageAsync(args, stoppingToken);
            await args.CompleteMessageAsync(args.Message, stoppingToken);
        };

        _processor.ProcessErrorAsync += HandleErrorAsync;

        logger.LogInformation("Iniciando consumer Service Bus para {QueueOrTopic}", queueOrTopic);

        await _processor.StartProcessingAsync(stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        logger.LogInformation("Parando consumer Service Bus para {QueueOrTopic}", queueOrTopic);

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
