# Feature: Portfolio Dashboard & Metrics

- **Status**: `Active`
- **Owner / Area**: `Full-Stack`
- **Last Verified**: `2026-12-13`
- **Related ADRs**: [ADR-0001](../adr/ADR-0001-clean-architecture-and-cqrs.md), [ADR-0003](../adr/ADR-0003-dual-currency-price-and-async-fx.md), [ADR-0004](../adr/ADR-0004-fifo-and-wash-sale-flagging.md), [ADR-0006](../adr/ADR-0006-angular-signals-and-clarity-design-system.md)

## 1. Purpose & User Value

Gives the user an immediate, under-five-second view of their entire multi-asset portfolio: total portfolio value, unrealized and realized profit/loss, net deposits, cost basis, and per-asset holdings breakdown with portfolio allocation percentages.

## 2. Business Rules & Domain Invariants

- **Display Currency Constraint**: `GetPortfolioMetricsQueryHandler` hardcodes `FiatCurrency.DefaultDisplayCurrency` (`USD`) when running `IInventoryCalculator.CalculateInventory` and fetching market prices (`IAssetMarketDataService.GetMarketDataAsync`). `PortfolioMetricsCalculator` performs no internal FX conversion; it assumes holdings and spot prices share the same currency (`USD`).
- **Empty Portfolio Short-Circuit**: If there are no transactions in the database, `GetPortfolioMetricsQueryHandler` immediately returns an empty `PortfolioMetricsDto` without calling market data providers.
- **Open vs. Fully Exited Holdings**: `InventoryCalculator.GenerateAssetHoldings` omits assets whose remaining FIFO quantity is `<= 0`, so the Dashboard only lists active holdings (`Quantity > 0`).
- **Missing Market Price Fallback**: If an asset's `ExternalId` is missing or a market provider returns no price, `AssetMarketDataService` defaults `Price` to `0m` (and `PortfolioMetricsCalculator` defaults missing `pricesUsd` entries to `0`).
- **Per-Holding Metric Formulas (`PortfolioMetricsCalculator`)**:
  - `CurrentValue = Quantity * CurrentPrice`
  - `TotalCostBasis = Quantity * AvgCost`
  - `OpenPL = CurrentValue - TotalCostBasis`
  - `OpenReturn = AvgCost > 0 ? ((CurrentPrice / AvgCost) - 1) * 100 : 0`
  - `RealizedReturn = CostBasisOfSold > 0 ? RealizedPL / CostBasisOfSold * 100 : 0`
  - `TotalPL = OpenPL + RealizedPL`
  - `AllocationPercentage = TotalPortfolioValueUsd > 0 ? CurrentValue / TotalPortfolioValueUsd * 100 : 0`
- **Portfolio Aggregate Formulas**:
  - `TotalPortfolioValueUsd = Sum(CurrentValue)`
  - `TotalCostBasisUsd = Sum(TotalCostBasis)`
  - `TotalUnrealizedProfitLossUsd = Sum(OpenPL)`
  - `TotalRealizedProfitLossUsd = Sum(RealizedPL)`
  - `NetDepositsUsd = TotalCostBasisUsd - TotalRealizedProfitLossUsd` (closed-system identity: `TotalIn - TotalOut = (TotalIn - CostOfSold) - (TotalOut - CostOfSold)`)
  - `TotalProfitLossUsd = TotalUnrealizedProfitLossUsd + TotalRealizedProfitLossUsd`
  - `UnrealizedProfitLossPercentage = TotalCostBasisUsd > 0 ? TotalUnrealizedProfitLossUsd / TotalCostBasisUsd * 100 : 0`
  - `TotalReturn = NetDepositsUsd > 0 ? TotalProfitLossUsd / NetDepositsUsd * 100 : 0`
- **UI Sorting & Allocation Thresholds**:
  - `mapToDashboardRows` (`dashboard.mapper.ts`) uppercases `symbol`, falls back to `h.id` if `name` or `symbol` is empty, and sorts rows descending by `currentValue` (`holdingsPrice`). No interactive column sorting is enabled on the dashboard table.
  - Allocation bar intensity tiers in the template: dominant (`>= 40%`), medium (`>= 15%` and `< 40%`), faint (`< 15%`).

## 3. End-to-End Flow

```mermaid
sequenceDiagram
    participant UI as DashboardComponent
    participant API as PortfolioController
    participant Handler as GetPortfolioMetricsQueryHandler
    participant Inv as InventoryCalculator
    participant Mkt as AssetMarketDataService
    participant Calc as PortfolioMetricsCalculator

    UI->>API: GET /api/Portfolio/metrics
    API->>Handler: Send(GetPortfolioMetricsQuery)
    Handler->>Inv: CalculateInventory(transactions, USD)
    Inv-->>Handler: PortfolioReport (Holdings in USD)
    Handler->>Mkt: GetMarketDataAsync(holdingIds, USD)
    Mkt-->>Handler: Dictionary<Guid, AssetMarketData>
    Handler->>Calc: CalculateMetrics(holdings, currentPricesUsd)
    Calc-->>Handler: PortfolioMetrics
    Handler-->>API: PortfolioMetricsDto
    API-->>UI: 200 OK (6 Bento KPIs + Holdings Table)
```

## 4. Technical Touchpoints

### Backend
- **Controllers / Endpoints**: `GET /api/Portfolio/metrics` (`src/Portfolio.API/Controllers/PortfolioController.cs`)
- **CQRS Queries**: `GetPortfolioMetricsQuery` → `GetPortfolioMetricsQueryHandler` (`src/Portfolio.Application/CQRS/Queries/`)
- **Mappers & DTOs**: `PortfolioMetricsMapper`, `PortfolioMetricsDto`, `EnrichedAssetHoldingDto`
- **Domain Services & Value Objects**: `InventoryCalculator`, `AssetMarketDataService`, `PortfolioMetricsCalculator`, `PortfolioMetrics`, `EnrichedAssetHolding`, `AssetHolding`, `AssetMarketData`

### Frontend
- **Routes**: `/` (`DashboardComponent` in `src/Portfolio.Client/src/app/features/dashboard/dashboard.component.ts`)
- **Services & State**: `PortfolioService.getPortfolioMetrics()`, `CurrencyService.defaultCurrency` (read once on init; no UI currency switcher)
- **Key Files & Components**: `dashboard.mapper.ts`, `dashboard-row.ts`, `app-asset-avatar`, `app-badge`, `app-skeleton`, `app-empty-state`
- **Bento Grid Cards (6)**: `Portfolio Value`, `Profit & Loss` (with `totalReturn` badge), `Net Deposits`, `Cost Basis`, `Unrealized P/L`, `Realized P/L`
- **Table Columns (7)**: `Asset`, `Price`, `Holdings`, `Avg Cost`, `Open P/L`, `Realized P/L`, `Allocation`

## 5. Configuration, Errors & Known Gaps

- **Error Handling**: Returns `200 OK` with empty metrics when no transactions exist; market provider failures degrade gracefully to `0m` prices.
- **Known Limitations / Technical Debt**:
  - `PortfolioMetricsCalculator.EnrichHoldings` computes a local `totalReturn` variable but omits assigning `TotalReturn` in the `new EnrichedAssetHolding { ... }` object initializer, leaving `EnrichedAssetHolding.TotalReturn` at `0`.
  - `TwelveDataProvider.GetPricesAsync` returns stock/ETF prices in USD regardless of the requested `FiatCurrency` parameter, which currently matches `DefaultDisplayCurrency = USD` but would require FX conversion if the dashboard display currency becomes configurable.
  - `DashboardComponent` has no UI currency switcher; `baseCurrency` is read once on initialization.
