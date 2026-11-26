using Portfolio.Domain.Enums;
using Portfolio.Domain.ValueObjects;
using Xunit;

namespace Portfolio.Domain.Tests;

public class FiatCurrencyTests
{
    [Fact]
    public void ToUnitPrice_Usd_ReturnsUsd1AndNullEurWithUsdInputCurrency()
    {
        // Act
        Price price = FiatCurrency.USD.ToPrice();

        // Assert
        Assert.Equal(1m, price.USD);
        Assert.Null(price.EUR);
        Assert.Equal(FiatCurrency.USD, price.InputCurrency);
    }

    [Fact]
    public void ToUnitPrice_Eur_ReturnsEur1AndNullUsdWithEurInputCurrency()
    {
        // Act
        Price price = FiatCurrency.EUR.ToPrice();

        // Assert
        Assert.Null(price.USD);
        Assert.Equal(1m, price.EUR);
        Assert.Equal(FiatCurrency.EUR, price.InputCurrency);
    }
}
