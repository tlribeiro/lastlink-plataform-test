using System.Linq.Expressions;
using FluentAssertions;
using LastLink.Receivables.Application.DTOs;
using LastLink.Receivables.Application.Queries.GetAdvances;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Ports.Repositories;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Queries;

public class GetAdvancesQueryHandlerTests
{
    private readonly IAdvanceRequestRepository _advanceRepository = Substitute.For<IAdvanceRequestRepository>();
    private readonly GetAdvancesQueryHandler _handler;

    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public GetAdvancesQueryHandlerTests()
    {
        _handler = new GetAdvancesQueryHandler(_advanceRepository);
    }

    [Fact]
    public async Task Handle_SemFiltros_DeveRetornarTodos()
    {
        var items = BuildAdvanceList(3);
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            1, 10, "created_at", false,
            Arg.Any<CancellationToken>())
            .Returns((items, 3));

        var query = new GetAdvancesQuery();

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(3);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalCount.Should().Be(3);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task Handle_ComCreatorId_DeveFiltrarPorCreator()
    {
        var items = BuildAdvanceList(2);
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((items, 2));

        var query = new GetAdvancesQuery(CreatorId: CreatorId);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_ComStatus_DeveFiltrarPorStatus()
    {
        var items = BuildAdvanceList(1, AdvanceStatus.Pending);
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((items, 1));

        var query = new GetAdvancesQuery(Status: "Pending");

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(1);
        result.Items[0].Status.Should().Be("Pending");
    }

    [Fact]
    public async Task Handle_PageSizeAcimaDo100_DeveLimitarEm100()
    {
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((new List<AdvanceRequest>(), 0));

        var query = new GetAdvancesQuery(PageSize: 500);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task Handle_PageSizeZero_DeveUsar1()
    {
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((new List<AdvanceRequest>(), 0));

        var query = new GetAdvancesQuery(PageSize: 0);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.PageSize.Should().Be(1);
    }

    [Fact]
    public async Task Handle_OrdenacaoAscendente_DevePassarAscending()
    {
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((new List<AdvanceRequest>(), 0));

        var query = new GetAdvancesQuery(SortDirection: "asc");

        await _handler.Handle(query, CancellationToken.None);

        await _advanceRepository.Received(1).GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), true,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Paginacao_DeveCalcularTotalPages()
    {
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((BuildAdvanceList(10), 47));

        var query = new GetAdvancesQuery(Page: 1, PageSize: 10);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.TotalCount.Should().Be(47);
        result.TotalPages.Should().Be(5);
    }

    [Fact]
    public async Task Handle_StatusInvalido_DeveIgnorarFiltroDeStatus()
    {
        _advanceRepository.GetPagedAsync(
            Arg.Any<Expression<Func<AdvanceRequest, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((new List<AdvanceRequest>(), 0));

        var query = new GetAdvancesQuery(Status: "StatusInvalido");

        await _handler.Handle(query, CancellationToken.None);

        await _advanceRepository.Received(1).GetPagedAsync(
            null,
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    private static IReadOnlyList<AdvanceRequest> BuildAdvanceList(int count, AdvanceStatus status = AdvanceStatus.Pending)
    {
        return Enumerable.Range(1, count).Select(i => new AdvanceRequest
        {
            Id = Guid.NewGuid(),
            CreatorId = CreatorId,
            GrossAmount = i * 100m,
            FeePercentage = 5m,
            FeeAmount = i * 5m,
            NetAmount = i * 95m,
            Status = status
        }).ToList();
    }
}
