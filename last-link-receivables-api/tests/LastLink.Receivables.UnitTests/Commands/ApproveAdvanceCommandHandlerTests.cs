using FluentAssertions;
using LastLink.Receivables.Application.Commands.ApproveAdvance;
using LastLink.Receivables.Application.Interfaces;
using LastLink.Receivables.Application.Messages;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Commands;

public class ApproveAdvanceCommandHandlerTests
{
    private readonly IAdvanceRequestRepository _advanceRepository = Substitute.For<IAdvanceRequestRepository>();
    private readonly ICreatorBalanceRepository _balanceRepository = Substitute.For<ICreatorBalanceRepository>();
    private readonly IServiceBusPublisher _serviceBusPublisher = Substitute.For<IServiceBusPublisher>();
    private readonly IServiceBusSettings _serviceBusSettings = Substitute.For<IServiceBusSettings>();
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly ILogger<ApproveAdvanceCommandHandler> _logger = Substitute.For<ILogger<ApproveAdvanceCommandHandler>>();
    private readonly ApproveAdvanceCommandHandler _handler;

    private static readonly Guid AdvanceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const string AdminUserId = "admin-001";

    public ApproveAdvanceCommandHandlerTests()
    {
        _serviceBusSettings.AdvanceProcessingQueue.Returns("advance-processing");

        _handler = new ApproveAdvanceCommandHandler(
            _advanceRepository, _balanceRepository, _serviceBusPublisher, _serviceBusSettings, _mediator, _logger);

        // Default: creator com saldo suficiente
        _balanceRepository.GetByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns(new CreatorBalance { CreatorId = CreatorId, PendingBalance = 5000m });
    }

    [Fact]
    public async Task Handle_SolicitacaoPendente_DeveAprovar()
    {
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new ApproveAdvanceCommand(AdvanceId, AdminUserId);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Status.Should().Be("Approved");
        advance.Status.Should().Be(AdvanceStatus.Approved);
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
        var command = new ApproveAdvanceCommand(AdvanceId, AdminUserId);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Somente solicitações pendentes podem ser aprovadas.");
    }

    [Fact]
    public async Task Handle_SolicitacaoInexistente_DeveLancarDomainException()
    {
        var command = new ApproveAdvanceCommand(AdvanceId, AdminUserId);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns((AdvanceRequest?)null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Solicitação de antecipação não encontrada.");
    }

    [Fact]
    public async Task Handle_SaldoInsuficiente_DeveLancarDomainException()
    {
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new ApproveAdvanceCommand(AdvanceId, AdminUserId);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);
        _balanceRepository.GetByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns(new CreatorBalance { CreatorId = CreatorId, PendingBalance = 500m });

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Saldo a liberar insuficiente para aprovar a antecipação.");
    }

    [Fact]
    public async Task Handle_SemSaldo_DeveLancarDomainException()
    {
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new ApproveAdvanceCommand(AdvanceId, AdminUserId);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);
        _balanceRepository.GetByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns((CreatorBalance?)null);

        var act = () => _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Saldo a liberar insuficiente para aprovar a antecipação.");
    }

    [Fact]
    public async Task Handle_AposAprovar_DevePublicarNoServiceBusComSessionId()
    {
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new ApproveAdvanceCommand(AdvanceId, AdminUserId);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        await _handler.Handle(command, CancellationToken.None);

        await _serviceBusPublisher.Received(1).PublishAsync(
            "advance-processing",
            Arg.Is<AdvanceProcessingMessage>(m => m.AdvanceId == AdvanceId),
            CreatorId.ToString(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AposAprovar_DevePublicarNotificacaoDeHistorico()
    {
        var advance = BuildAdvance(AdvanceStatus.Pending);
        var command = new ApproveAdvanceCommand(AdvanceId, AdminUserId);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        await _handler.Handle(command, CancellationToken.None);

        await _mediator.Received(1).Publish(
            Arg.Is<AdvanceStatusChangedNotification>(n =>
                n.Action == "Solicitação aprovada" &&
                n.UserType == UserType.Admin &&
                n.UserId == AdminUserId),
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
