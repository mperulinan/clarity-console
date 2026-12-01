using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Application.Interfaces;
using Portfolio.Application.Models;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Interfaces;

namespace Portfolio.Application.CQRS.Commands;

/// <summary>
/// Orchestrates the two-phase commit of imported broker transactions:
/// resolves missing assets via IImportAssetResolver, maps rows to domain Transaction entities via IBrokerTransactionMapper,
/// persists the batch atomically, enqueues exchange rate background syncs, and invalidates the preview session.
/// </summary>
public class CommitImportTransactionsCommandHandler(
    IUnitOfWork uow,
    IImportAssetResolver assetResolver,
    IBackgroundTaskQueue backgroundQueue,
    IImportPreviewStore previewStore,
    IEnumerable<IBrokerTransactionMapper> brokerMappers)
    : IRequestHandler<CommitImportTransactionsCommand, ImportTransactionsResultDto>
{
    public async Task<ImportTransactionsResultDto> Handle(
        CommitImportTransactionsCommand command,
        CancellationToken cancellationToken)
    {
        var session = previewStore.Get(command.PreviewToken)
            ?? throw new InvalidOperationException("The import preview session has expired or does not exist. Please upload the CSV again.");

        var brokerMapper = GetBrokerMapper(session.BrokerKey);
        var actionableRows = FilterActionableRows(
            session.Rows,
            command.ExcludedBrokerTransactionIds,
            command.OverriddenSymbols);

        // Phase A: Resolve/auto-create any missing assets
        var symbolToAssetId = await ResolveMissingAssetsAsync(actionableRows, cancellationToken);

        // Phase B: Map rows to Transaction entities and persist batch
        var (createdTransactions, warnings) = await CreateTransactionsAsync(
            actionableRows,
            symbolToAssetId,
            brokerMapper);

        await PersistAndEnqueueSyncAsync(createdTransactions, cancellationToken);
        previewStore.Remove(command.PreviewToken);

        return new ImportTransactionsResultDto(
            ImportedCount: createdTransactions.Count,
            SkippedCount: session.Rows.Count - createdTransactions.Count,
            Warnings: warnings);
    }

    private IBrokerTransactionMapper GetBrokerMapper(string brokerKey) =>
        brokerMappers.FirstOrDefault(m => string.Equals(m.BrokerKey, brokerKey, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"No transaction mapper registered for broker '{brokerKey}'.");

    private static List<ImportedTransactionRowPreview> FilterActionableRows(
        IReadOnlyList<ImportedTransactionRowPreview> rows,
        IReadOnlyList<string>? excludedBrokerTransactionIds,
        IReadOnlyDictionary<string, string>? overriddenSymbols)
    {
        var excludedSet = excludedBrokerTransactionIds?.ToHashSet() ?? [];
        var overrides = overriddenSymbols ?? new Dictionary<string, string>();

        return rows
            .Select(r => ApplySymbolOverride(r, overrides))
            .Where(r => !r.IsDuplicate && !r.IsUnresolvable && !excludedSet.Contains(r.Raw.BrokerTransactionId))
            .ToList();
    }

    private static ImportedTransactionRowPreview ApplySymbolOverride(
        ImportedTransactionRowPreview row,
        IReadOnlyDictionary<string, string> overrides)
    {
        if (!overrides.TryGetValue(row.Raw.BrokerTransactionId, out var sym) || string.IsNullOrWhiteSpace(sym))
            return row;

        return row with
        {
            ResolvedSymbol = sym.Trim().ToUpperInvariant(),
            IsUnresolvable = false,
            ResolvedAssetId = null
        };
    }

    private Task<IReadOnlyDictionary<string, Guid>> ResolveMissingAssetsAsync(
        IEnumerable<ImportedTransactionRowPreview> actionableRows,
        CancellationToken cancellationToken)
    {
        var assetsToSync = actionableRows
            .Where(r => r.ResolvedAssetId is null && !string.IsNullOrWhiteSpace(r.ResolvedSymbol))
            .Select(r => new ImportAssetToResolve(r.ResolvedSymbol!, r.ResolvedAssetType));

        return assetResolver.ResolveMissingAssetsAsync(assetsToSync, cancellationToken);
    }

    private async Task<(List<Transaction> Created, List<string> Warnings)> CreateTransactionsAsync(
        IEnumerable<ImportedTransactionRowPreview> actionableRows,
        IReadOnlyDictionary<string, Guid> symbolToAssetId,
        IBrokerTransactionMapper brokerMapper)
    {
        var createdTransactions = new List<Transaction>();
        var warnings = new List<string>();

        foreach (var previewRow in actionableRows)
        {
            var targetAssetId = ResolveTargetAssetId(previewRow, symbolToAssetId);
            if (!targetAssetId.HasValue)
            {
                var raw = previewRow.Raw;
                warnings.Add($"Skipped order '{raw.BrokerTransactionId}' because asset '{raw.ProductName}' ({raw.Isin}) could not be resolved.");
                continue;
            }

            var transaction = brokerMapper.MapToTransaction(previewRow.Raw, targetAssetId.Value);
            await uow.Transactions.AddAsync(transaction);
            createdTransactions.Add(transaction);
        }

        return (createdTransactions, warnings);
    }

    private static Guid? ResolveTargetAssetId(
        ImportedTransactionRowPreview previewRow,
        IReadOnlyDictionary<string, Guid> symbolToAssetId)
    {
        if (previewRow.ResolvedAssetId.HasValue)
            return previewRow.ResolvedAssetId;

        if (previewRow.ResolvedSymbol is not null && symbolToAssetId.TryGetValue(previewRow.ResolvedSymbol, out var syncedId))
            return syncedId;

        return null;
    }

    private async Task PersistAndEnqueueSyncAsync(
        IReadOnlyCollection<Transaction> createdTransactions,
        CancellationToken cancellationToken)
    {
        if (createdTransactions.Count == 0)
            return;

        await uow.SaveChangesAsync(cancellationToken);

        foreach (var tx in createdTransactions)
        {
            await backgroundQueue.QueueBackgroundWorkItemAsync(new SyncTransactionExchangeRateCommand(tx.Id));
        }
    }
}
