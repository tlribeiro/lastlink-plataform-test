using LastLink.Receivables.Application.Interfaces;

namespace LastLink.Receivables.Infrastructure.Messaging;

public class ServiceBusOptions : IServiceBusSettings
{
    public const string SectionName = "ServiceBus";

    public ServiceBusQueuesOptions Queues { get; init; } = new();

    public string AdvanceProcessingQueue => Queues.AdvanceProcessing;
}

public class ServiceBusQueuesOptions
{
    public string AdvanceProcessing { get; init; } = "advance-processing";
}
