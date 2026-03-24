using FluentAssertions;
using LastLink.Receivables.Application.Commands.CancelAdvance;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Commands;

public class CancelAdvanceCommandHandlerTests
{
    private readonly IAdvanceRequestRepository _advanceRepository = Substitute.For<IAdvanceRequestRepository>();
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly ILogger<CancelAdvanceCommandHandler> _logger = Substitute.For<ILogger<CancelAdvanceCommandHandler>>();
    private readonly CancelAdvanceCommandHandler _handler;

    private static readonly Guid AdvanceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public CancelAdvanceCommandHandlerTests()
    {
        _handler = new CancelAdvanceCommandHandler(_advanceRepository, _mediator, _logger);
    }

    [Fact]
    public async Task Handle_SolicitacaoPendente_DeveCancelarComMotivo()
    {
        // Arrange
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new CancelAdvanceCommand(AdvanceId, "Não preciso mais");

        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Status.Should().Be("Cancelled");
        result.CancellationReason.Should().Be("Não preciso mais");
        advance.Status.Should().Be(AdvanceStatus.Cancelled);

        _advanceRepository.Received(1).Update(advance);
        await _advanceRepository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(AdvanceStatus.Approved)]
    [InlineData(AdvanceStatus.Rejected)]
    [InlineData(AdvanceStatus.Cancelled)]
    [InlineData(AdvanceStatus.Received)]
    public async Task Handle_SolicitacaoNaoPendente_DeveLancarDomainException(AdvanceStatus status)
    {
        // Arrange
        var advance = BuildAdvance(status);
        var command = new CancelAdvanceCommand(AdvanceId, "Quero cancelar");

        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Somente solicitações pendentes podem ser canceladas.");
    }

    [Fact]
    public async Task Handle_SolicitacaoInexistente_DeveLancarDomainException()
    {
        // Arrange
        var command = new CancelAdvanceCommand(AdvanceId, "Quero cancelar");
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns((AdvanceRequest?)null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Solicitação de antecipação não encontrada.");
    }

    [Fact]
    public async Task Handle_AposCancelar_DevePublicarNotificacaoDeHistorico()
    {
        // Arrange
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new CancelAdvanceCommand(AdvanceId, "Motivo do cancelamento");

        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        await _mediator.Received(1).Publish(
            Arg.Is<AdvanceStatusChangedNotification>(n =>
                n.Action == "Solicitação cancelada" &&
                n.UserType == UserType.Creator &&
                n.Note == "Motivo do cancelamento"),
            Arg.Any<CancellationToken>());
    }

    private static AdvanceRequest BuildAdvance(AdvanceStatus status) => new()
    {
        Id = AdvanceId,
        CreatorId = CreatorId,
        GrossAmount = 1000m,
        FeePercentage = 5m,
        FeeAmount = 50m,
        NetAmount = 950m,
        Status = status
    };
}
