using Portfolio.Application.DTOs;
using Portfolio.Application.Interfaces;
using Portfolio.Application.Models;
using Portfolio.Domain.Enums;
using Portfolio.Domain.Interfaces;

namespace Portfolio.Application.Services;

/// <summary>
/// Classifies each raw imported row into a preview row by:
///   - Flagging duplicates from <paramref name="existingBrokerTransactionIds"/>.
///   - Short-circuiting to a fiat asset for cash rows (non-Swap types, even when referencing a stock ISIN).
///   - Resolving the asset via the ISIN-to-asset map from <see cref="IImportTickerResolver"/>.
///   - Checking local DB for the asset (Stock first, then ETF) to populate <c>ResolvedAssetId</c>.
///   - Marking rows as <c>WillAutoCreate</c> when the asset exists externally but not locally.
///   - Marking rows as <c>IsUnresolvable</c> when the ISIN could not be resolved at all.
/// </summary>
public class ImportPreviewClassifier(IUnitOfWork uow) : IImportPreviewClassifier
{
    public async Task<IReadOnlyList<ImportedTransactionRowPreview>> ClassifyRowsAsync(
        IReadOnlyList<ImportedTransactionRow> rawRows,
        IReadOnlyDictionary<string, AssetDto?> isinToAsset,
        IReadOnlySet<string> existingBrokerTransactionIds,
        CancellationToken cancellationToken = default)
    {
        var previewRows = new List<ImportedTransactionRowPreview>(rawRows.Count);

        foreach (var row in rawRows)
        {
            previewRows.Add(await ClassifyRowAsync(row, isinToAsset, existingBrokerTransactionIds, cancellationToken));
        }

        return previewRows;
    }

    private async Task<ImportedTransactionRowPreview> ClassifyRowAsync(
        ImportedTransactionRow row,
        IReadOnlyDictionary<string, AssetDto?> isinToAsset,
        IReadOnlySet<string> existingBrokerTransactionIds,
        CancellationToken cancellationToken)
    {
        var isDuplicate = existingBrokerTransactionIds.Contains(row.BrokerTransactionId);
        var duplicateWarning = isDuplicate ? "Transaction already imported." : null;

        if (row.TransactionType is not null && row.TransactionType != TransactionType.Swap)
            return ClassifyCashRow(row, isDuplicate, duplicateWarning);

        if (isinToAsset.TryGetValue(row.Isin, out var resolvedSearchAsset) && resolvedSearchAsset is not null)
            return await ClassifySecurityRowAsync(row, resolvedSearchAsset, isDuplicate, duplicateWarning, cancellationToken);

        return new ImportedTransactionRowPreview(
            Raw: row,
            ResolvedSymbol: null,
            ResolvedAssetId: null,
            WillAutoCreate: false,
            IsDuplicate: isDuplicate,
            IsUnresolvable: true,
            WarningMessage: duplicateWarning ?? $"Could not resolve ticker symbol for ISIN '{row.Isin}'.",
            ResolvedAssetType: null);
    }

    private static ImportedTransactionRowPreview ClassifyCashRow(
        ImportedTransactionRow row,
        bool isDuplicate,
        string? duplicateWarning)
    {
        var currencyCode = !string.IsNullOrWhiteSpace(row.TotalCurrency)
            ? row.TotalCurrency
            : row.PriceCurrency;

        if (!string.IsNullOrWhiteSpace(currencyCode) &&
            FiatCurrency.TryFromValue(currencyCode.Trim().ToLowerInvariant(), out var fiatCurrency))
        {
            return new ImportedTransactionRowPreview(
                Raw: row,
                ResolvedSymbol: fiatCurrency.Symbol,
                ResolvedAssetId: fiatCurrency.Id,
                WillAutoCreate: false,
                IsDuplicate: isDuplicate,
                IsUnresolvable: false,
                WarningMessage: duplicateWarning,
                ResolvedAssetType: AssetType.Fiat.Value);
        }

        return new ImportedTransactionRowPreview(
            Raw: row,
            ResolvedSymbol: null,
            ResolvedAssetId: null,
            WillAutoCreate: false,
            IsDuplicate: isDuplicate,
            IsUnresolvable: true,
            WarningMessage: duplicateWarning ?? $"Unsupported fiat currency '{currencyCode}' for {row.TransactionType!.Name} transaction.",
            ResolvedAssetType: null);
    }

    private async Task<ImportedTransactionRowPreview> ClassifySecurityRowAsync(
        ImportedTransactionRow row,
        AssetDto resolvedSearchAsset,
        bool isDuplicate,
        string? duplicateWarning,
        CancellationToken cancellationToken)
    {
        var assetType = AssetTypeParser.ParseOrDefault(resolvedSearchAsset.Type, AssetType.Stock);
        var localAsset = await uow.Assets.GetBySymbolAsync(resolvedSearchAsset.Symbol, assetType, cancellationToken);

        return new ImportedTransactionRowPreview(
            Raw: row,
            ResolvedSymbol: resolvedSearchAsset.Symbol,
            ResolvedAssetId: localAsset?.Id,
            WillAutoCreate: localAsset is null,
            IsDuplicate: isDuplicate,
            IsUnresolvable: false,
            WarningMessage: duplicateWarning,
            ResolvedAssetType: localAsset?.Type.Value ?? resolvedSearchAsset.Type);
    }
}

