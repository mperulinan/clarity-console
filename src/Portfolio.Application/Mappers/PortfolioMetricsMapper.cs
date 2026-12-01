using Portfolio.Application.DTOs;
using Portfolio.Domain.ValueObjects;

namespace Portfolio.Application.Mappers;

public static class PortfolioMetricsMapper
{
    public static PortfolioMetricsDto ToDto(this PortfolioMetrics metrics) => new()
    {
        Holdings = [.. metrics.Holdings.Select(ToDto)],
        TotalPortfolioValueUsd = metrics.TotalPortfolioValueUsd,
        TotalCostBasisUsd = metrics.TotalCostBasisUsd,
        NetDepositsUsd = metrics.NetDepositsUsd,
        TotalUnrealizedProfitLossUsd = metrics.TotalUnrealizedProfitLossUsd,
        TotalRealizedProfitLossUsd = metrics.TotalRealizedProfitLossUsd,
        TotalProfitLossUsd = metrics.TotalProfitLossUsd,
        UnrealizedProfitLossPercentage = metrics.UnrealizedProfitLossPercentage,
        TotalReturn = metrics.TotalReturn
    };

    public static EnrichedAssetHoldingDto ToDto(this EnrichedAssetHolding holding) => new()
    {
        Id = holding.Id,
        Symbol = holding.Symbol,
        Name = holding.Name,
        ImageUrl = holding.ImageUrl,
        Quantity = holding.Quantity,
        CurrentPrice = holding.CurrentPrice,
        CurrentValue = holding.CurrentValue,
        AvgCost = holding.AvgCost,
        TotalCostBasis = holding.TotalCostBasis,
        CostBasisOfSold = holding.CostBasisOfSold,
        OpenPL = holding.OpenPL,
        OpenReturn = holding.OpenReturn,
        RealizedPL = holding.RealizedPL,
        RealizedReturn = holding.RealizedReturn,
        TotalPL = holding.TotalPL,
        TotalReturn = holding.TotalReturn,
        AllocationPercentage = holding.AllocationPercentage
    };
}
