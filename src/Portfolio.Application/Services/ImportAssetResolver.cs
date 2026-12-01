using MediatR;
using Microsoft.Extensions.Logging;
using Portfolio.Application.CQRS.Commands;
using Portfolio.Application.DTOs;
using Portfolio.Application.Interfaces;
using Portfolio.Application.Models;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Enums;
using Portfolio.Domain.Interfaces;

namespace Portfolio.Application.Services;

/// <summary>
/// Resolves asset IDs for imported transaction symbols, auto-creating missing stock or ETF assets via SyncAssetCommand.
/// </summary>
public class ImportAssetResolver(
    IUnitOfWork uow,
    IMediator mediator,
    ILogger<ImportAssetResolver> logger) : IImportAssetResolver
{
    public async Task<IReadOnlyDictionary<string, Guid>> ResolveMissingAssetsAsync(
        IEnumerable<ImportAssetToResolve> assets,
        CancellationToken cancellationToken = default)
    {
        var distinctAssets = DeduplicateAssets(assets);
        var symbolToAssetId = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in distinctAssets)
        {
            var resolvedAsset = await ResolveSingleAssetAsync(item, cancellationToken);
            if (resolvedAsset is not null)
            {
                symbolToAssetId[item.Symbol] = resolvedAsset.Id;
            }
            else
            {
                logger.LogWarning("Failed to resolve newly synced asset for symbol '{Symbol}'", item.Symbol);
            }
        }

        return symbolToAssetId;
    }

    public Task<IReadOnlyDictionary<string, Guid>> ResolveMissingAssetsAsync(
        IEnumerable<string> symbols,
        CancellationToken cancellationToken = default) =>
        ResolveMissingAssetsAsync(symbols.Select(s => new ImportAssetToResolve(s)), cancellationToken);

    private static List<ImportAssetToResolve> DeduplicateAssets(IEnumerable<ImportAssetToResolve> assets) =>
        assets
            .Where(a => !string.IsNullOrWhiteSpace(a.Symbol))
            .GroupBy(a => a.Symbol, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ImportAssetToResolve(
                g.Key,
                g.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.AssetType))?.AssetType))
            .ToList();

    private async Task<Asset?> ResolveSingleAssetAsync(
        ImportAssetToResolve item,
        CancellationToken cancellationToken)
    {
        var requestedType = AssetTypeParser.TryParse(item.AssetType);
        var existingAsset = await FindExistingAssetAsync(item.Symbol, requestedType, cancellationToken);

        if (existingAsset is not null)
            return existingAsset;

        // Auto-create using provided type, or default to Stock if type is unknown.
        var targetType = requestedType == AssetType.Etf ? AssetType.Etf : AssetType.Stock;
        return await CreateAndFetchAssetAsync(item.Symbol, targetType, cancellationToken);
    }

    private async Task<Asset?> FindExistingAssetAsync(
        string symbol,
        AssetType? requestedType,
        CancellationToken cancellationToken)
    {
        // Prefer resolving with the type from the caller when provided; fallback order if missing: Stock then Etf
        AssetType[] candidateTypes = requestedType is not null
            ? [requestedType, requestedType == AssetType.Stock ? AssetType.Etf : AssetType.Stock]
            : [AssetType.Stock, AssetType.Etf];

        foreach (var candidateType in candidateTypes)
        {
            var asset = await uow.Assets.GetBySymbolAsync(symbol, candidateType, cancellationToken);
            if (asset is not null)
                return asset;
        }

        return null;
    }

    private async Task<Asset?> CreateAndFetchAssetAsync(
        string symbol,
        AssetType targetType,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Auto-creating asset for symbol '{Symbol}' with type '{Type}'", symbol, targetType.Value);

        await mediator.Send(new SyncAssetCommand(new AssetDto
        {
            Symbol = symbol,
            Type = targetType.Value,
            Name = symbol,
            ExternalId = symbol
        }), cancellationToken);

        return await uow.Assets.GetBySymbolAsync(symbol, targetType, cancellationToken);
    }
}
