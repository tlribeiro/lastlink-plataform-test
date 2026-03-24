using FluentAssertions;
using LastLink.Receivables.Application.Queries.GetCreatorTaxes;
using LastLink.Receivables.Domain.Constants;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Ports.Repositories;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Queries;

public class GetCreatorTaxesQueryHandlerTests
{
    private readonly ICreatorReferenceRepository _creatorRepository = Substitute.For<ICreatorReferenceRepository>();
    private readonly GetCreatorTaxesQueryHandler _handler;

    public GetCreatorTaxesQueryHandlerTests()
    {
        _handler = new GetCreatorTaxesQueryHandler(_creatorRepository);
    }

    [Fact]
    public async Task Handle_DeveRetornarTodosCreators()
    {
        var creators = BuildCreatorList(3);
        _creatorRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(creators);

        var query = new GetCreatorTaxesQuery();

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(3);
        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Handle_SemTaxaPersonalizada_DeveRetornarPadrao()
    {
        var creators = new List<CreatorReference>
        {
            new() { Id = Guid.NewGuid(), Name = "Creator Padrao" }
        };
        _creatorRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(creators);

        var query = new GetCreatorTaxesQuery();

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items[0].AdvanceFeePercentage.Should().Be(DefaultFees.AdvancePercentage);
        result.Items[0].SaleFeePercentage.Should().Be(DefaultFees.SalePercentage);
    }

    [Fact]
    public async Task Handle_ComTaxaPersonalizada_DeveRetornarTaxaDoCreator()
    {
        var creators = new List<CreatorReference>
        {
            new() { Id = Guid.NewGuid(), Name = "Creator VIP", AdvanceFeePercentage = 2m, SaleFeePercentage = 4m }
        };
        _creatorRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(creators);

        var query = new GetCreatorTaxesQuery();

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items[0].AdvanceFeePercentage.Should().Be(2m);
        result.Items[0].SaleFeePercentage.Should().Be(4m);
    }

    [Fact]
    public async Task Handle_Paginacao_DevePaginar()
    {
        var creators = BuildCreatorList(15);
        _creatorRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(creators);

        var query = new GetCreatorTaxesQuery(Page: 2, PageSize: 5);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(5);
        result.Page.Should().Be(2);
        result.TotalCount.Should().Be(15);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task Handle_PageSizeAcimaDo100_DeveLimitar()
    {
        _creatorRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new List<CreatorReference>());

        var query = new GetCreatorTaxesQuery(PageSize: 500);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.PageSize.Should().Be(100);
    }

    private static IReadOnlyList<CreatorReference> BuildCreatorList(int count)
    {
        return Enumerable.Range(1, count).Select(i => new CreatorReference
        {
            Id = Guid.NewGuid(),
            Name = $"Creator {i}"
        }).ToList();
    }
}
