using Portfolio.Application.CQRS.Queries;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.Tests.CQRS.Queries;

public class GetFiatCurrencyQueriesTests
{
    [Fact]
    public async Task GetFiatCurrencies_Always_ReturnsAllSupportedFiatCurrencies()
    {
        // Arrange
        var handler = new GetFiatCurrenciesQueryHandler();

        // Act
        var result = await handler.Handle(new GetFiatCurrenciesQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(FiatCurrency.List.Count, result.Count);
        Assert.Contains(result, c => c.Symbol == FiatCurrency.USD.Symbol);
        Assert.Contains(result, c => c.Symbol == FiatCurrency.EUR.Symbol);
    }

    [Fact]
    public async Task GetTaxCurrency_Always_ReturnsConfiguredTaxCurrency()
    {
        // Arrange
        var handler = new GetTaxCurrencyQueryHandler();

        // Act
        var result = await handler.Handle(new GetTaxCurrencyQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(FiatCurrency.TaxCurrency.Symbol, result.Symbol);
        Assert.Equal(FiatCurrency.TaxCurrency.Id, result.Id);
    }

    [Fact]
    public async Task GetDefaultDisplayCurrency_Always_ReturnsConfiguredDefaultDisplayCurrency()
    {
        // Arrange
        var handler = new GetDefaultDisplayCurrencyQueryHandler();

        // Act
        var result = await handler.Handle(new GetDefaultDisplayCurrencyQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(FiatCurrency.DefaultDisplayCurrency.Symbol, result.Symbol);
        Assert.Equal(FiatCurrency.DefaultDisplayCurrency.Id, result.Id);
    }
}
