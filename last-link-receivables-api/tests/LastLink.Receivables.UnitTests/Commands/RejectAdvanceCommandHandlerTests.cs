using FluentAssertions;
using LastLink.Receivables.Application.Commands.RejectAdvance;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Commands;

public class RejectAdvanceCommandHandlerTests
{
    private readonly IAdvanceRequestRepository _advanceRepository = Substitute.For<IAdvanceRequestRepository>();
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly ILogger<RejectAdvanceCommandHandler> _logger = Substitute.For<ILogger<RejectAdvanceCommandHandler>>();
    private readonly RejectAdvanceCommandHandler _handler;

    private static readonly Guid AdvanceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private const string AdminUserId = "admin-001";

    public RejectAdvanceCommandHandlerTests()
    {
        _handler = new RejectAdvanceCommandHandler(_advanceRepository, _mediator, _logger);
    }

    [Fact]
    public async Task Handle_SolicitacaoPendente_DeveRecusarComMotivo()
    {
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new RejectAdvanceCommand(AdvanceId, AdminUserId, "Documentação insuficiente");
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Status.Should().Be("Rejected");
        result.RejectionReason.Should().Be("Documentação insuficiente");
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
        var advance = BuildAdvance(status);
        var command = new RejectAdvanceCommand(AdvanceId, AdminUserId, "Motivo");
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Somente solicitações pendentes podem ser recusadas.");
    }

    [Fact]
    public async Task Handle_SolicitacaoInexistente_DeveLancarDomainException()
    {
        var command = new RejectAdvanceCommand(AdvanceId, AdminUserId, "Motivo");
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns((AdvanceRequest?)null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Solicitação de antecipação não encontrada.");
    }

    [Fact]
    public async Task Handle_AposRecusar_DevePublicarNotificacaoDeHistorico()
    {
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new RejectAdvanceCommand(AdvanceId, AdminUserId, "Motivo da recusa");
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        await _handler.Handle(command, CancellationToken.None);

        await _mediator.Received(1).Publish(
            Arg.Is<AdvanceStatusChangedNotification>(n =>
                n.Action == "Solicitação recusada" &&
                n.UserType == UserType.Admin &&
                n.Note == "Motivo da recusa"),
            Arg.Any<CancellationToken>());
    }

    private static AdvanceRequest BuildAdvance(AdvanceStatus status) => new()
    {
        Id = AdvanceId,
        CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        GrossAmount = 1000m,
        FeePercentage = 5m,
        FeeAmount = 50m,
        NetAmount = 950m,
        Status = status
    };
}
