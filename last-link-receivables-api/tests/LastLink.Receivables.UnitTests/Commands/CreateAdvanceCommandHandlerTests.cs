using FluentAssertions;
using LastLink.Receivables.Application.Commands.CreateAdvance;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Application.Services;
using LastLink.Receivables.Domain.Constants;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Commands;

public class CreateAdvanceCommandHandlerTests
{
    private readonly IAdvanceRequestRepository _advanceRepository = Substitute.For<IAdvanceRequestRepository>();
    private readonly ICreatorBalanceRepository _balanceRepository = Substitute.For<ICreatorBalanceRepository>();
    private readonly IAdvanceCalculationService _calculationService = Substitute.For<IAdvanceCalculationService>();
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly ILogger<CreateAdvanceCommandHandler> _logger = Substitute.For<ILogger<CreateAdvanceCommandHandler>>();
    private readonly CreateAdvanceCommandHandler _handler;

    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public CreateAdvanceCommandHandlerTests()
    {
        _handler = new CreateAdvanceCommandHandler(
            _advanceRepository, _balanceRepository, _calculationService, _mediator, _logger);
    }

    private void SetupCalculation(decimal amount, decimal feePercentage, decimal feeAmount, decimal netAmount)
    {
        _calculationService.CalculateAsync(CreatorId, amount, Arg.Any<CancellationToken>())
            .Returns(new AdvanceRequestDto(
                Id: Guid.Empty, CreatorId: CreatorId, CreatorName: "Creator Teste",
                GrossAmount: amount, FeePercentage: feePercentage,
                FeeAmount: feeAmount, NetAmount: netAmount,
                Status: "Simulated", RejectionReason: null, CancellationReason: null,
                ReleasedAt: null, CreatedAt: DateTime.UtcNow));
    }

    private void SetupBalance(decimal pendingBalance)
    {
        _balanceRepository.GetByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns(new CreatorBalance { CreatorId = CreatorId, PendingBalance = pendingBalance });
    }

    [Fact]
    public async Task Handle_ComDadosValidos_DeveCriarAntecipacaoComTaxaPadrao()
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, 1000m);
        SetupBalance(2000m);
        _advanceRepository.HasPendingByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        SetupCalculation(1000m, DefaultFees.AdvancePercentage, 50m, 950m);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.GrossAmount.Should().Be(1000m);
        result.FeePercentage.Should().Be(DefaultFees.AdvancePercentage);
        result.FeeAmount.Should().Be(50m);
        result.NetAmount.Should().Be(950m);
        result.Status.Should().Be("Pending");
        result.CreatorId.Should().Be(CreatorId);

        await _advanceRepository.Received(1).AddAsync(Arg.Any<AdvanceRequest>(), Arg.Any<CancellationToken>());
        await _advanceRepository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComTaxaPersonalizada_DeveUsarTaxaDoCreator()
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, 1000m);
        SetupBalance(5000m);
        _advanceRepository.HasPendingByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        SetupCalculation(1000m, 3.5m, 35m, 965m);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.FeePercentage.Should().Be(3.5m);
        result.FeeAmount.Should().Be(35m);
        result.NetAmount.Should().Be(965m);
    }

    [Fact]
    public async Task Handle_CreatorInexistente_DeveLancarDomainException()
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, 500m);
        SetupBalance(5000m);
        _advanceRepository.HasPendingByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        _calculationService.CalculateAsync(CreatorId, 500m, Arg.Any<CancellationToken>())
            .Returns<AdvanceRequestDto>(x => throw new DomainException($"Creator {CreatorId} não encontrado."));

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage($"Creator {CreatorId} não encontrado.");
    }

    [Fact]
    public async Task Handle_SaldoALiberarInsuficiente_DeveLancarDomainException()
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, 500m);
        _balanceRepository.GetByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns(new CreatorBalance { CreatorId = CreatorId, PendingBalance = 50m });

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Saldo a liberar insuficiente para antecipação.");
    }

    [Fact]
    public async Task Handle_SemRegistroDeSaldo_DeveLancarDomainException()
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, 500m);
        _balanceRepository.GetByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns((CreatorBalance?)null);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Saldo a liberar insuficiente para antecipação.");
    }

    [Fact]
    public async Task Handle_ComAntecipacaoPendente_DeveLancarDomainException()
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, 500m);
        SetupBalance(5000m);
        _advanceRepository.HasPendingByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(true);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Já existe uma solicitação de antecipação pendente.");
    }

    [Fact]
    public async Task Handle_AposCriar_DevePublicarNotificacaoDeHistorico()
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, 1000m);
        SetupBalance(2000m);
        _advanceRepository.HasPendingByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        SetupCalculation(1000m, DefaultFees.AdvancePercentage, 50m, 950m);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        await _mediator.Received(1).Publish(
            Arg.Is<AdvanceStatusChangedNotification>(n =>
                n.Action == "Solicitação criada" &&
                n.UserType == UserType.Creator &&
                n.UserId == CreatorId.ToString()),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(200, 10)]
    [InlineData(1000, 50)]
    [InlineData(333.33, 16.67)]
    public async Task Handle_DeveCalcularTaxaCorretamente(decimal valor, decimal taxaEsperada)
    {
        // Arrange
        var command = new CreateAdvanceCommand(CreatorId, valor);
        SetupBalance(10000m);
        _advanceRepository.HasPendingByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        SetupCalculation(valor, DefaultFees.AdvancePercentage, taxaEsperada, valor - taxaEsperada);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.FeeAmount.Should().Be(taxaEsperada);
        result.NetAmount.Should().Be(valor - taxaEsperada);
    }
}
