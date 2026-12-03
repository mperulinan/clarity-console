using Portfolio.Application.CQRS.Queries;
using Portfolio.Application.Tests.Fakes;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.Tests.CQRS.Queries;

public class GetTransactionsQueryHandlerTests
{
    [Fact]
    public async Task Handle_WithTransactions_ReturnsDtosOrderedByDateAscending()
    {
        // Arrange
        var uow = new FakeUnitOfWork();
        var olderDate = new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        var newerDate = new DateTime(2025, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var newerTx = Transaction.Create(
            newerDate, TransactionType.Deposit, null, FiatCurrency.TaxCurrency.Id,
            0, 200, spotPriceUSD: 1.1m, spotPriceEUR: 1m, spotPriceInputCurrency: FiatCurrency.TaxCurrency);
        var olderTx = Transaction.Create(
            olderDate, TransactionType.Deposit, null, FiatCurrency.TaxCurrency.Id,
            0, 100, spotPriceUSD: 1.1m, spotPriceEUR: 1m, spotPriceInputCurrency: FiatCurrency.TaxCurrency);

        await uow.Transactions.AddAsync(newerTx);
        await uow.Transactions.AddAsync(olderTx);

        var handler = new GetTransactionsQueryHandler(uow);

        // Act
        var result = await handler.Handle(new GetTransactionsQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(olderDate, result[0].Date);
        Assert.Equal(100, result[0].AmountReceived);
        Assert.Equal(newerDate, result[1].Date);
        Assert.Equal(200, result[1].AmountReceived);
    }

    [Fact]
    public async Task Handle_EmptyRepository_ReturnsEmptyList()
    {
        // Arrange
        var uow = new FakeUnitOfWork();
        var handler = new GetTransactionsQueryHandler(uow);

        // Act
        var result = await handler.Handle(new GetTransactionsQuery(), CancellationToken.None);

        // Assert
        Assert.Empty(result);
    }
}
