using FluentAssertions;
using LastLink.Receivables.Application.Services;
using LastLink.Receivables.Domain.Constants;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Services;

public class AdvanceCalculationServiceTests
{
    private readonly ICreatorReferenceRepository _creatorRepository = Substitute.For<ICreatorReferenceRepository>();
    private readonly AdvanceCalculationService _service;

    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public AdvanceCalculationServiceTests()
    {
        _service = new AdvanceCalculationService(_creatorRepository);
    }

    [Fact]
    public async Task CalculateAsync_ComTaxaPadrao_DeveRetornarValoresCorretos()
    {
        // Arrange
        var creator = new CreatorReference { Id = CreatorId, Name = "Creator Teste" };
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);

        // Act
        var result = await _service.CalculateAsync(CreatorId, 1000m, CancellationToken.None);

        // Assert
        result.GrossAmount.Should().Be(1000m);
        result.FeePercentage.Should().Be(DefaultFees.AdvancePercentage);
        result.FeeAmount.Should().Be(50m);
        result.NetAmount.Should().Be(950m);
        result.Status.Should().Be("Simulated");
        result.CreatorId.Should().Be(CreatorId);
        result.CreatorName.Should().Be("Creator Teste");
        result.Id.Should().Be(Guid.Empty);
    }

    [Fact]
    public async Task CalculateAsync_ComTaxaPersonalizada_DeveUsarTaxaDoCreator()
    {
        // Arrange
        var creator = new CreatorReference { Id = CreatorId, Name = "Creator VIP", AdvanceFeePercentage = 3.5m };
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);

        // Act
        var result = await _service.CalculateAsync(CreatorId, 1000m, CancellationToken.None);

        // Assert
        result.FeePercentage.Should().Be(3.5m);
        result.FeeAmount.Should().Be(35m);
        result.NetAmount.Should().Be(965m);
    }

    [Fact]
    public async Task CalculateAsync_CreatorInexistente_DeveLancarDomainException()
    {
        // Arrange
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns((CreatorReference?)null);

        // Act
        var act = () => _service.CalculateAsync(CreatorId, 500m, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage($"Creator {CreatorId} não encontrado.");
    }

    [Theory]
    [InlineData(200, 10)]
    [InlineData(1000, 50)]
    [InlineData(333.33, 16.67)]
    public async Task CalculateAsync_DeveCalcularTaxaCorretamente(decimal valor, decimal taxaEsperada)
    {
        // Arrange
        var creator = new CreatorReference { Id = CreatorId, Name = "Creator Teste" };
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);

        // Act
        var result = await _service.CalculateAsync(CreatorId, valor, CancellationToken.None);

        // Assert
        result.FeeAmount.Should().Be(taxaEsperada);
        result.NetAmount.Should().Be(valor - taxaEsperada);
    }
}
