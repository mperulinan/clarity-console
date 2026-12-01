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
        if (row.TransactionType is not null && row.TransactionType != TransactionType.Swap)
            return BuildFiatTransaction(row, row.TransactionType, targetAssetId);

        return BuildSwapTransaction(row, targetAssetId);
    }

    private Transaction BuildSwapTransaction(ImportedTransactionRow row, Guid targetAssetId)
    {
        var quantity = row.Quantity
            ?? throw new InvalidOperationException($"Trade row '{row.BrokerTransactionId}' is missing a valid unit quantity.");

        var isBuy = quantity > 0;
        var fromAssetId = isBuy ? FiatCurrency.EUR.Id : targetAssetId;
        var toAssetId = isBuy ? targetAssetId : FiatCurrency.EUR.Id;
        var amountSpent = isBuy ? Math.Abs(row.TotalAmount) : Math.Abs(quantity);
        var amountReceived = isBuy ? Math.Abs(quantity) : Math.Abs(row.TotalAmount);

        var transaction = Transaction.CreateSwap(
            date: row.Date,
            fromAssetId: fromAssetId,
            toAssetId: toAssetId,
            amountSpent: amountSpent,
            amountReceived: amountReceived,
            fee: row.FeeEur ?? 0m,
            feeAssetId: FiatCurrency.EUR.Id,
            notes: FormatImportNotes(row),
            brokerTransactionId: row.BrokerTransactionId);

        var isUsdPriced = string.Equals(row.PriceCurrency, "USD", StringComparison.OrdinalIgnoreCase);
        ApplyUsdEurExchangeRateIfNeeded(transaction, isUsdPriced, row.FxRate);

        return transaction;
    }

    private Transaction BuildFiatTransaction(
        ImportedTransactionRow row,
        TransactionType type,
        Guid targetAssetId)
    {
        var fromAssetId = type.RequiresFromAsset ? targetAssetId : (Guid?)null;
        var toAssetId = type.RequiresToAsset ? targetAssetId : (Guid?)null;
        var amountSpent = type.RequiresFromAsset ? Math.Abs(row.TotalAmount) : 0m;
        var amountReceived = type.RequiresToAsset ? Math.Abs(row.TotalAmount) : 0m;

        var currencySymbol = !string.IsNullOrWhiteSpace(row.TotalCurrency)
            ? row.TotalCurrency
            : row.PriceCurrency ?? FiatCurrency.EUR.Symbol;

        var inputCurrency = FiatCurrency.Parse(currencySymbol);
        var unitPrice = inputCurrency.ToPrice();

        var transaction = Transaction.Create(
            date: row.Date,
            transactionType: type,
            fromAssetId: fromAssetId,
            toAssetId: toAssetId,
            amountSpent: amountSpent,
            amountReceived: amountReceived,
            spotPriceUSD: unitPrice.USD,
            spotPriceEUR: unitPrice.EUR,
            spotPriceInputCurrency: unitPrice.InputCurrency,
            notes: FormatImportNotes(row),
            brokerTransactionId: row.BrokerTransactionId);

        ApplyUsdEurExchangeRateIfNeeded(transaction, inputCurrency == FiatCurrency.USD, row.FxRate);

        return transaction;
    }

    private string FormatImportNotes(ImportedTransactionRow row) =>
        $"Imported from {DisplayName} ({row.ProductName}). Order ID: {row.BrokerTransactionId}";

    private static void ApplyUsdEurExchangeRateIfNeeded(Transaction transaction, bool isUsdDenominated, decimal? fxRate)
    {
        if (!isUsdDenominated || fxRate is not > 0)
            return;

        // DEGIRO quotes "Tipo de cambio" as EUR -> USD (e.g. 1 EUR = 1.0635 USD).
        // Domain UsdEurExchangeRate is USD -> EUR (e.g. 1 USD = 0.9403 EUR).
        decimal usdToEurRate = 1m / fxRate.Value;
        transaction.UpdateExchangeRates(usdToEurRate);
    }
}
