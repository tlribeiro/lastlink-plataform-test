using FluentAssertions;
using LastLink.Receivables.Application.Notifications;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Ports.Repositories;
using LastLink.Receivables.Infrastructure.Persistence;
using LastLink.Receivables.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Services;

public class AdvanceProcessingServiceTests
{
    private readonly IAdvanceRequestRepository _advanceRepository = Substitute.For<IAdvanceRequestRepository>();
    private readonly ICreatorBalanceRepository _balanceRepository = Substitute.For<ICreatorBalanceRepository>();
    private readonly IPlatformAccountRepository _platformRepository = Substitute.For<IPlatformAccountRepository>();
    private readonly AppDbContext _dbContext;
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly ILogger<AdvanceProcessingService> _logger = Substitute.For<ILogger<AdvanceProcessingService>>();
    private readonly AdvanceProcessingService _service;

    private static readonly Guid AdvanceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public AdvanceProcessingServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        _dbContext = new AppDbContext(options);

        _service = new AdvanceProcessingService(
            _advanceRepository, _balanceRepository, _platformRepository,
            _dbContext, _mediator, _logger);
    }

    [Fact]
    public async Task Process_AntecipacaoInexistente_DeveIgnorar()
    {
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>())
            .Returns((AdvanceRequest?)null);

        await _service.ProcessAsync(AdvanceId);

        await _balanceRepository.DidNotReceive()
            .GetByCreatorIdTrackingAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(AdvanceStatus.Pending)]
    [InlineData(AdvanceStatus.Rejected)]
    [InlineData(AdvanceStatus.Cancelled)]
    public async Task Process_StatusNaoAprovado_DeveIgnorar(AdvanceStatus status)
    {
        var advance = BuildAdvance(status);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        await _service.ProcessAsync(AdvanceId);

        await _balanceRepository.DidNotReceive()
            .GetByCreatorIdTrackingAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Process_JaLiberada_DeveIgnorarDuplicata()
    {
        var advance = BuildAdvance(AdvanceStatus.Approved);
        advance.ReleasedAt = DateTime.UtcNow.AddMinutes(-10);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);

        await _service.ProcessAsync(AdvanceId);

        await _balanceRepository.DidNotReceive()
            .GetByCreatorIdTrackingAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Process_SaldoInsuficiente_DeveLancarExcecao()
    {
        var advance = BuildAdvance(AdvanceStatus.Approved);
        var balance = new CreatorBalance { CreatorId = CreatorId, PendingBalance = 500m };
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);
        _balanceRepository.GetByCreatorIdTrackingAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(balance);

        var act = () => _service.ProcessAsync(AdvanceId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Saldo a liberar insuficiente*");
    }

    [Fact]
    public async Task Process_SemSaldo_DeveLancarExcecao()
    {
        var advance = BuildAdvance(AdvanceStatus.Approved);
        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);
        _balanceRepository.GetByCreatorIdTrackingAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns((CreatorBalance?)null);

        var act = () => _service.ProcessAsync(AdvanceId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Saldo não encontrado*");
    }

    [Fact]
    public async Task Process_Aprovada_DevePublicarHistorico()
    {
        var advance = BuildAdvance(AdvanceStatus.Approved);
        var balance = new CreatorBalance { CreatorId = CreatorId, PendingBalance = 5000m, AvailableBalance = 0m };
        var platform = new PlatformAccount { Balance = 0m };

        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);
        _balanceRepository.GetByCreatorIdTrackingAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(balance);
        _platformRepository.GetSingleAsync(Arg.Any<CancellationToken>()).Returns(platform);

        await _service.ProcessAsync(AdvanceId);

        await _mediator.Received(1).Publish(
            Arg.Is<AdvanceStatusChangedNotification>(n =>
                n.Action == "Saldo liberado" &&
                n.UserId == "plataforma"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Process_Aprovada_DeveMovimentarSaldo()
    {
        var advance = BuildAdvance(AdvanceStatus.Approved);
        var balance = new CreatorBalance { CreatorId = CreatorId, PendingBalance = 5000m, AvailableBalance = 0m };
        var platform = new PlatformAccount { Balance = 100m };

        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);
        _balanceRepository.GetByCreatorIdTrackingAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(balance);
        _platformRepository.GetSingleAsync(Arg.Any<CancellationToken>()).Returns(platform);

        await _service.ProcessAsync(AdvanceId);

        balance.PendingBalance.Should().Be(4000m);
        balance.AvailableBalance.Should().Be(950m);
        platform.Balance.Should().Be(150m);
        advance.ReleasedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Process_Aprovada_DeveRegistrarTransacoesNoExtrato()
    {
        var advance = BuildAdvance(AdvanceStatus.Approved);
        var balance = new CreatorBalance { CreatorId = CreatorId, PendingBalance = 5000m, AvailableBalance = 0m };
        var platform = new PlatformAccount { Balance = 0m };

        _advanceRepository.GetByIdAsync(AdvanceId, Arg.Any<CancellationToken>()).Returns(advance);
        _balanceRepository.GetByCreatorIdTrackingAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(balance);
        _platformRepository.GetSingleAsync(Arg.Any<CancellationToken>()).Returns(platform);

        await _service.ProcessAsync(AdvanceId);

        var transactions = await _dbContext.BalanceTransactions.ToListAsync();
        transactions.Should().HaveCount(2);
        transactions.Should().Contain(t => t.Type == TransactionType.Advance && t.Amount == 1000m);
        transactions.Should().Contain(t => t.Type == TransactionType.Fee && t.Amount == 50m);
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
