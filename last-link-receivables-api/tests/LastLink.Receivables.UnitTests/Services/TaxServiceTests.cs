using FluentAssertions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Domain.Constants;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Exceptions;
using LastLink.Receivables.Domain.Ports.Repositories;
using LastLink.Receivables.Infrastructure.Services;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Services;

public class TaxServiceTests
{
    private readonly ICreatorReferenceRepository _creatorRepository = Substitute.For<ICreatorReferenceRepository>();
    private readonly TaxService _service;

    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public TaxServiceTests()
    {
        _service = new TaxService(_creatorRepository);
    }

    [Fact]
    public async Task GetByCreatorId_SemTaxaPersonalizada_DeveRetornarTaxaPadrao()
    {
        var creator = new CreatorReference { Id = CreatorId, Name = "Creator Teste" };
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);

        var result = await _service.GetByCreatorIdAsync(CreatorId);

        result.AdvanceFeePercentage.Should().Be(DefaultFees.AdvancePercentage);
        result.SaleFeePercentage.Should().Be(DefaultFees.SalePercentage);
    }

    [Fact]
    public async Task GetByCreatorId_ComTaxaPersonalizada_DeveRetornarTaxaDoCreator()
    {
        var creator = new CreatorReference
        {
            Id = CreatorId, Name = "Creator VIP",
            AdvanceFeePercentage = 3.5m, SaleFeePercentage = 5.99m
        };
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);

        var result = await _service.GetByCreatorIdAsync(CreatorId);

        result.AdvanceFeePercentage.Should().Be(3.5m);
        result.SaleFeePercentage.Should().Be(5.99m);
    }

    [Fact]
    public async Task GetByCreatorId_CreatorInexistente_DeveLancarDomainException()
    {
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns((CreatorReference?)null);

        var act = () => _service.GetByCreatorIdAsync(CreatorId);

        await act.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task Update_DeveAtualizarTaxas()
    {
        var creator = new CreatorReference { Id = CreatorId, Name = "Creator Teste" };
        var request = new UpdateCreatorTaxRequest(2.5m, 4.99m);
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns(creator);

        var result = await _service.UpdateAsync(CreatorId, request);

        result.AdvanceFeePercentage.Should().Be(2.5m);
        result.SaleFeePercentage.Should().Be(4.99m);
        _creatorRepository.Received(1).Update(creator);
        await _creatorRepository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_CreatorInexistente_DeveLancarDomainException()
    {
        _creatorRepository.GetByIdAsync(CreatorId, Arg.Any<CancellationToken>()).Returns((CreatorReference?)null);
        var request = new UpdateCreatorTaxRequest(3m, 5m);

        var act = () => _service.UpdateAsync(CreatorId, request);

        await act.Should().ThrowAsync<DomainException>();
    }
}
