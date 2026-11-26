using Portfolio.Application.Interfaces;
using Portfolio.Application.Models;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Enums;
using Portfolio.Domain.ValueObjects;

namespace Portfolio.Application.Mappers;

/// <summary>
/// DEGIRO-specific transaction mapping strategy.
/// Maps DEGIRO's EUR base currency legs, quantity sign conventions, and fees into domain Transaction entities.
/// </summary>
public class DegiroBrokerTransactionMapper : IBrokerTransactionMapper
{
    public string BrokerKey => "degiro";
    public string DisplayName => "DEGIRO";

    public Transaction MapToTransaction(
        ImportedTransactionRow row,
        Guid targetAssetId)
    {
        var txType = row.TransactionType;
        if (txType != null && txType != TransactionType.Swap)
        {
            var fromAssetId = txType.RequiresFromAsset ? targetAssetId : (Guid?)null;
            var toAssetId   = txType.RequiresToAsset   ? targetAssetId : (Guid?)null;
            var amountSpent    = txType.RequiresFromAsset ? Math.Abs(row.TotalAmount) : 0m;
            var amountReceived = txType.RequiresToAsset   ? Math.Abs(row.TotalAmount) : 0m;
            return BuildFiatTransaction(row, txType, fromAssetId, toAssetId, amountSpent, amountReceived);
        }

        decimal quantity = row.Quantity
            ?? throw new InvalidOperationException($"Trade row '{row.BrokerTransactionId}' is missing a valid unit quantity.");

        Guid swapFromAssetId;
        Guid swapToAssetId;
        decimal swapAmountSpent;
        decimal swapAmountReceived;

        if (quantity > 0)
        {
            // BUY: Swap EUR -> Stock
            swapFromAssetId = FiatCurrency.EUR.Id;
            swapToAssetId = targetAssetId;
            swapAmountSpent = Math.Abs(row.TotalAmount);
            swapAmountReceived = Math.Abs(quantity);
        }
        else
        {
            // SELL: Swap Stock -> EUR
            swapFromAssetId = targetAssetId;
            swapToAssetId = FiatCurrency.EUR.Id;
            swapAmountSpent = Math.Abs(quantity);
            swapAmountReceived = Math.Abs(row.TotalAmount);
        }

        var transaction = Transaction.CreateSwap(
            date: row.Date,
            fromAssetId: swapFromAssetId,
            toAssetId: swapToAssetId,
            amountSpent: swapAmountSpent,
            amountReceived: swapAmountReceived,
            fee: row.FeeEur ?? 0m,
            feeAssetId: FiatCurrency.EUR.Id,
            notes: $"Imported from {DisplayName} ({row.ProductName}). Order ID: {row.BrokerTransactionId}",
            brokerTransactionId: row.BrokerTransactionId
        );

        if (string.Equals(row.PriceCurrency, "USD", StringComparison.OrdinalIgnoreCase) &&
            row.FxRate.HasValue && row.FxRate.Value > 0)
        {
            // DEGIRO quotes "Tipo de cambio" as EUR -> USD (e.g. 1 EUR = 1.0635 USD).
            // Domain UsdEurExchangeRate is USD -> EUR (e.g. 1 USD = 0.9403 EUR).
            decimal usdToEurRate = 1m / row.FxRate.Value;
            transaction.UpdateExchangeRates(usdToEurRate);
        }

        return transaction;
    }

    private Transaction BuildFiatTransaction(
        ImportedTransactionRow row,
        TransactionType type,
        Guid? fromAssetId,
        Guid? toAssetId,
        decimal amountSpent,
        decimal amountReceived)
    {
        var currencySymbol = !string.IsNullOrWhiteSpace(row.TotalCurrency)
            ? row.TotalCurrency
            : row.PriceCurrency ?? FiatCurrency.EUR.Symbol;
        FiatCurrency inputCurrency = FiatCurrency.Parse(currencySymbol);
        Price unitPrice = inputCurrency.ToPrice();

        Transaction transaction = Transaction.Create(
            date: row.Date,
            transactionType: type,
            fromAssetId: fromAssetId,
            toAssetId: toAssetId,
            amountSpent: amountSpent,
            amountReceived: amountReceived,
            spotPriceUSD: unitPrice.USD,
            spotPriceEUR: unitPrice.EUR,
            spotPriceInputCurrency: unitPrice.InputCurrency,
            notes: $"Imported from {DisplayName} ({row.ProductName}). Order ID: {row.BrokerTransactionId}",
            brokerTransactionId: row.BrokerTransactionId
        );

        if (inputCurrency == FiatCurrency.USD && row.FxRate is > 0)
        {
            decimal usdToEurRate = 1m / row.FxRate.Value;
            transaction.UpdateExchangeRates(usdToEurRate);
        }

        return transaction;
    }
}
