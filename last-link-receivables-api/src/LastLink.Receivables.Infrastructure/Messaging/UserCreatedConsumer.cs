using System.Text.Json;
using Azure.Messaging.ServiceBus;
using LastLink.Receivables.Application.Messages;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LastLink.Receivables.Infrastructure.Messaging;

public class UserCreatedConsumer(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    ILogger<UserCreatedConsumer> logger)
    : ServiceBusConsumer(client, "user-events", logger, "receivables-sub")
{
    protected override async Task HandleMessageAsync(
        ProcessMessageEventArgs args,
        CancellationToken cancellationToken)
    {
        var userEvent = JsonSerializer.Deserialize<UserCreatedEvent>(args.Message.Body.ToString())
            ?? throw new InvalidOperationException("Mensagem inválida no tópico user-events.");

        if (userEvent.Role != "Creator")
        {
            logger.LogInformation("Usuário {UserId} com role {Role} ignorado (não é Creator).", userEvent.UserId, userEvent.Role);
            return;
        }

        logger.LogInformation("Processando evento UserCreated para creator {UserId} ({Name})", userEvent.UserId, userEvent.Name);

        using var scope = scopeFactory.CreateScope();
        var creatorRepository = scope.ServiceProvider.GetRequiredService<ICreatorReferenceRepository>();

        var existing = await creatorRepository.GetByIdAsync(userEvent.UserId, cancellationToken);
        if (existing is not null)
        {
            logger.LogInformation("Creator {UserId} já existe. Atualizando nome.", userEvent.UserId);
            existing.Name = userEvent.Name;
            creatorRepository.Update(existing);
            await creatorRepository.SaveChangesAsync(cancellationToken);
            return;
        }

        var creator = new CreatorReference
        {
            Id = userEvent.UserId,
            Name = userEvent.Name
        };

        await creatorRepository.AddAsync(creator, cancellationToken);
        await creatorRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("CreatorReference criado para {UserId} ({Name})", userEvent.UserId, userEvent.Name);
    }
}
