using System.Linq.Expressions;
using FluentAssertions;
using LastLink.Receivables.Application.Queries.GetTransactions;
using LastLink.Receivables.Domain.Entities;
using LastLink.Receivables.Domain.Enums;
using LastLink.Receivables.Domain.Ports.Repositories;
using NSubstitute;

namespace LastLink.Receivables.UnitTests.Queries;

public class GetTransactionsQueryHandlerTests
{
    private readonly IBalanceTransactionRepository _transactionRepository = Substitute.For<IBalanceTransactionRepository>();
    private readonly GetTransactionsQueryHandler _handler;

    private static readonly Guid CreatorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public GetTransactionsQueryHandlerTests()
    {
        _handler = new GetTransactionsQueryHandler(_transactionRepository);
    }

    [Fact]
    public async Task Handle_DeveRetornarTransacoesDoCreator()
    {
        var items = BuildTransactionList(3);
        _transactionRepository.GetPagedAsync(
            Arg.Any<Expression<Func<BalanceTransaction, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((items, 3));

        var query = new GetTransactionsQuery(CreatorId);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(3);
        result.TotalCount.Should().Be(3);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
    }

    [Fact]
    public async Task Handle_ComFiltroTipo_DeveFiltrar()
    {
        var items = BuildTransactionList(1, TransactionType.Fee);
        _transactionRepository.GetPagedAsync(
            Arg.Any<Expression<Func<BalanceTransaction, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((items, 1));

        var query = new GetTransactionsQuery(CreatorId, Type: "Fee");

        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(1);
        result.Items[0].Type.Should().Be("Fee");
    }

    [Fact]
    public async Task Handle_PageSizeAcimaDo100_DeveLimitar()
    {
        _transactionRepository.GetPagedAsync(
            Arg.Any<Expression<Func<BalanceTransaction, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((new List<BalanceTransaction>(), 0));

        var query = new GetTransactionsQuery(CreatorId, PageSize: 500);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task Handle_Paginacao_DeveCalcularTotalPages()
    {
        _transactionRepository.GetPagedAsync(
            Arg.Any<Expression<Func<BalanceTransaction, bool>>?>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<bool>(),
            Arg.Any<CancellationToken>())
            .Returns((BuildTransactionList(5), 25));

        var query = new GetTransactionsQuery(CreatorId, PageSize: 5);

        var result = await _handler.Handle(query, CancellationToken.None);

        result.TotalPages.Should().Be(5);
    }

    private static IReadOnlyList<BalanceTransaction> BuildTransactionList(int count, TransactionType type = TransactionType.Advance)
    {
        return Enumerable.Range(1, count).Select(i => new BalanceTransaction
        {
            Id = Guid.NewGuid(),
            CreatorId = CreatorId,
            Type = type,
            Amount = i * 100m,
            Description = $"Transação {i}"
        }).ToList();
    }
}
