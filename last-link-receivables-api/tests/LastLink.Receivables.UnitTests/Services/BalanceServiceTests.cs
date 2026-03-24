using FluentAssertions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using LastLink.Receivables.Infrastructure.Services;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Services;

public class BalanceServiceTests
{
    private readonly ICreatorBalanceRepository _balanceRepository = Substitute.For<ICreatorBalanceRepository>();
    private readonly ICreatorReferenceRepository _creatorRepository = Substitute.For<ICreatorReferenceRepository>();
    private readonly BalanceService _service;

    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public BalanceServiceTests()
    {
        _service = new BalanceService(_balanceRepository, _creatorRepository);
    }

    [Fact]
    public async Task GetByCreatorId_ComSaldoExistente_DeveRetornarSaldo()
    {
        // Arrange
        var balance = new CreatorBalance
        {
            CreatorId = CreatorId,
            AvailableBalance = 500m,
            PendingBalance = 200m,
            BlockedBalance = 50m,
            Creator = new CreatorReference { Id = CreatorId, Name = "Creator Teste" }
        };

        _balanceRepository.GetByCreatorIdWithCreatorAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(balance);

        // Act
        var result = await _service.GetByCreatorIdAsync(CreatorId);

        // Assert
        result.CreatorId.Should().Be(CreatorId);
        result.CreatorName.Should().Be("Creator Teste");
        result.AvailableBalance.Should().Be(500m);
        result.PendingBalance.Should().Be(200m);
        result.BlockedBalance.Should().Be(50m);
        result.TotalBalance.Should().Be(750m);
        result.Currency.Should().Be("BRL");
    }

    [Fact]
    public async Task GetByCreatorId_SemSaldo_DeveLancarDomainException()
    {
        // Arrange
        _balanceRepository.GetByCreatorIdWithCreatorAsync(CreatorId, Arg.Any<CancellationToken>())
            .Returns((CreatorBalance?)null);

        // Act
        var act = () => _service.GetByCreatorIdAsync(CreatorId);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage($"Saldo não encontrado para o creator {CreatorId}.");
    }

    [Fact]
    public async Task Create_CreatorNovo_DeveCriarCreatorESaldo()
    {
        // Arrange
        var request = new CreateCreatorBalanceRequest(CreatorId, "Creator Novo");

        _balanceRepository.ExistsByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns((CreatorReference?)null);

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        result.CreatorId.Should().Be(CreatorId);
        result.CreatorName.Should().Be("Creator Novo");
        result.AvailableBalance.Should().Be(0m);
        result.PendingBalance.Should().Be(0m);
        result.BlockedBalance.Should().Be(0m);
        result.TotalBalance.Should().Be(0m);

        await _creatorRepository.Received(1).AddAsync(Arg.Is<CreatorReference>(c => c.Id == CreatorId), Arg.Any<CancellationToken>());
        await _balanceRepository.Received(1).AddAsync(Arg.Any<CreatorBalance>(), Arg.Any<CancellationToken>());
        await _balanceRepository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_CreatorExistente_DeveUsarCreatorExistenteECriarSaldo()
    {
        // Arrange
        var creator = new CreatorReference { Id = CreatorId, Name = "Creator Existente" };
        var request = new CreateCreatorBalanceRequest(CreatorId, "Creator Existente");

        _balanceRepository.ExistsByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        result.CreatorName.Should().Be("Creator Existente");

        await _creatorRepository.DidNotReceive().AddAsync(Arg.Any<CreatorReference>(), Arg.Any<CancellationToken>());
        await _balanceRepository.Received(1).AddAsync(Arg.Any<CreatorBalance>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_SaldoJaExiste_DeveAtualizarValores()
    {
        // Arrange
        var creator = new CreatorReference { Id = CreatorId, Name = "Creator Teste" };
        var existing = new CreatorBalance
        {
            CreatorId = CreatorId,
            AvailableBalance = 100m,
            PendingBalance = 200m,
            BlockedBalance = 0m,
            Creator = creator
        };
        var request = new CreateCreatorBalanceRequest(CreatorId, "Creator Teste", PendingBalance: 5000m);

        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);
        _balanceRepository.GetByCreatorIdTrackingAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(existing);
        _balanceRepository.GetByCreatorIdWithCreatorAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(existing);

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        existing.PendingBalance.Should().Be(5000m);
        await _balanceRepository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _balanceRepository.DidNotReceive().AddAsync(Arg.Any<CreatorBalance>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ComTaxasPersonalizadas_DeveRepassarParaCreator()
    {
        // Arrange
        var request = new CreateCreatorBalanceRequest(CreatorId, "Creator VIP", 3.5m, 5.99m);

        _balanceRepository.ExistsByCreatorIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(false);
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns((CreatorReference?)null);

        // Act
        await _service.CreateAsync(request);

        // Assert
        await _creatorRepository.Received(1).AddAsync(
            Arg.Is<CreatorReference>(c =>
                c.AdvanceFeePercentage == 3.5m &&
                c.SaleFeePercentage == 5.99m),
            Arg.Any<CancellationToken>());
    }
}
