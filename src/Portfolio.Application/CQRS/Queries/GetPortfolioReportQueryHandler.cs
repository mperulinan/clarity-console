using MediatR;
using Microsoft.Extensions.Logging;
using Portfolio.Application.DTOs;
using Portfolio.Application.Mappers;
using Portfolio.Domain.Enums;
using Portfolio.Domain.Interfaces;
using Portfolio.Domain.ValueObjects;

namespace Portfolio.Application.CQRS.Queries;

public class GetPortfolioReportQueryHandler(
    IUnitOfWork unitOfWork,
    IInventoryCalculator inventoryCalculator,
    ILogger<GetPortfolioReportQueryHandler> logger)
    : IRequestHandler<GetPortfolioReportQuery, PortfolioReportDto>
{
    private static readonly FiatCurrency FinancialReportingCurrency = FiatCurrency.TaxCurrency;

    public async Task<PortfolioReportDto> Handle(GetPortfolioReportQuery query, CancellationToken cancellationToken)
    {
        logger.LogInformation("Generating portfolio report ({Currency})...", FinancialReportingCurrency.Value);

        var transactions = await unitOfWork.Transactions.GetAllAsync();
        var report = inventoryCalculator.CalculateInventory(transactions, FinancialReportingCurrency);
        var processedList = report.Transactions.ToList();

        var dto = new PortfolioReportDto
        {
            ReportingCurrency = FinancialReportingCurrency.Value.ToUpperInvariant(),
            Transactions = processedList.Select(pt => pt.ToDto()),
            Holdings = report.Holdings.Select(ToAssetHoldingDto),
            YearSummaries = BuildYearSummaries(processedList)
        };

        logger.LogInformation("Portfolio report generated with {TransactionCount} processed transactions.",
            processedList.Count);

        return dto;
    }

    private static List<YearSummaryDto> BuildYearSummaries(IReadOnlyList<ProcessedTransaction> processedTransactions) =>
        processedTransactions
            .GroupBy(pt => pt.Transaction.Date.Year)
            .Select(g => SummarizeYear(g.Key, g))
            .OrderByDescending(ys => ys.Year)
            .ToList();

    private static YearSummaryDto SummarizeYear(int year, IEnumerable<ProcessedTransaction> transactions)
    {
        decimal totalGains = 0;
        decimal totalLosses = 0;
        decimal disallowed = 0;
        int eventCount = 0;
        int errorCount = 0;

        foreach (var pt in transactions)
        {
            eventCount++;

            if (pt.Error is not null)
                errorCount++;

            if (!pt.ProfitLoss.HasValue)
                continue;

            var profitLoss = pt.ProfitLoss.Value;
            if (pt.IsLossDisallowed)
            {
                disallowed += Math.Abs(profitLoss);
            }
            else if (profitLoss >= 0)
            {
                totalGains += profitLoss;
            }
            else
            {
                totalLosses += profitLoss;
            }
        }

        return new YearSummaryDto
        {
            Year = year,
            TotalGains = totalGains,
            TotalLosses = totalLosses,
            NetPL = totalGains + totalLosses,
            DisallowedLosses = disallowed,
            EventCount = eventCount,
            ErrorCount = errorCount
        };
    }

    private static AssetHoldingDto ToAssetHoldingDto(AssetHolding holding) => new()
    {
        Id = holding.Id,
        Quantity = holding.Quantity,
        AvgCost = holding.AvgCost,
        RealizedPL = holding.RealizedPL,
        CostBasisOfSold = holding.CostBasisOfSold
    };
}
