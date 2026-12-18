# ADR-0001: Clean Architecture, DDD & MediatR CQRS

- **Status**: `Accepted`
- **Date**: `2026-12-18`
- **Related Features**: [Portfolio Dashboard](../features/portfolio-dashboard.md), [Transactions & Ledger](../features/transactions-and-ledger.md), [Asset Catalog & Market Data](../features/asset-catalog-and-market-data.md)

## Context

Financial calculations (FIFO lot tracking, tax-aware P&L, wash-sale flagging, and multi-currency pricing) must stay deterministic, exhaustively unit-testable, and isolated from SQL Server, Entity Framework Core, and third-party HTTP APIs. At the same time, API controllers risked accumulating business logic and direct repository calls.

## Decision

The backend (`Portfolio.slnx`) enforces a four-layer Clean Architecture with inward-pointing dependencies and CQRS via MediatR:

1. **`Portfolio.Domain`**: Contains entities (`Asset`, `Transaction`), rich SmartEnums, value objects (`Price`, `ProcessedTransaction`, `PortfolioMetrics`), domain services (`InventoryCalculator`, `PortfolioMetricsCalculator`, `AssetMarketDataService`, `TransactionPriceResolver`), and persistence/provider contracts (`IUnitOfWork`, `IAssetRepository`, `ITransactionRepository`, `IExchangeRateProvider`, `IAssetPriceProvider`). Has zero infrastructure or framework dependencies (only `Ardalis.SmartEnum` and `System.Security.Cryptography.Pkcs`).
2. **`Portfolio.Application`**: Orchestrates use cases via MediatR `IRequest` commands and queries (e.g., `AddTransactionCommand`, `GetPortfolioMetricsQuery`, `GetPortfolioReportQuery`), application-level ports (`IBackgroundTaskQueue`, `IAssetSearchService`), DTOs, and mappers.
3. **`Portfolio.Infrastructure`**: Implements Domain repositories (`AssetRepository`, `TransactionRepository`, `UnitOfWork`) with EF Core + SQL Server (`PortfolioContext`), caching decorators, and external API providers. Depends on `Portfolio.Application` (and transitively `Portfolio.Domain`) so infrastructure adapters can implement application-level workflow ports without polluting `Portfolio.Domain`.
4. **`Portfolio.API`**: Thin controllers (`AssetController`, `PortfolioController`, `TransactionController`) delegate both writes and reads through `IMediator.Send(..., cancellationToken)`, with modular composition-root extensions in `src/Portfolio.API/Extensions/` (`ServiceCollectionExtensions`, `WebApplicationExtensions`) and centralized `ArgumentExceptionHandler`.

## Alternatives Considered

- **Controllers calling repositories/services directly (N-tier without MediatR)**: Rejected because controllers grew fat and read/write orchestration duplicated mapping and cross-cutting concerns.
- **Placing all external workflow ports in `Portfolio.Domain`**: Rejected (and refactored out in commit `8e23b1b`) to keep `Portfolio.Domain` focused strictly on pure financial concepts rather than application-specific orchestration state.

## Consequences

### Positive
- Core financial domain rules (`InventoryCalculator`, `TransactionPriceResolver`, `PortfolioMetricsCalculator`) are unit-tested in isolation with `xUnit` and `NSubstitute`.
- Thin controllers pass `CancellationToken` consistently through MediatR handlers.
- Application layer ports prevent infrastructure leakage into `Portfolio.Domain`.

### Negative / Trade-offs
- Higher ceremony per endpoint (requires query/command record, handler, DTO, and mapper).
- `Portfolio.Infrastructure` depends on `Portfolio.Application` rather than sitting parallel to it, so teams must take care not to reference Application handlers from Infrastructure.

### Guardrails & Reversal Conditions
- Never add EF Core, HTTP, or provider SDK references to `Portfolio.Domain`.
- Keep all business validation and financial formulas inside Domain entities/services or Application handlers, never in API controllers.
