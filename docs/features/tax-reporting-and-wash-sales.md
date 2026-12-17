# Feature: Tax Reporting & Wash Sales

- **Status**: `Active`
- **Owner / Area**: `Full-Stack`
- **Last Verified**: `2026-12-13`
- **Related ADRs**: [ADR-0003](../adr/ADR-0003-dual-currency-price-and-async-fx.md), [ADR-0004](../adr/ADR-0004-fifo-and-wash-sale-flagging.md)

## 1. Purpose & User Value

Calculates chronological FIFO cost basis, realized gains/losses, and 2-month wash-sale flags in the configured tax reporting currency (`EUR`), presenting annual KPI summaries and an inspectable audit table for tax compliance.

## 2. Business Rules & Domain Invariants

### FIFO Inventory Engine (`InventoryCalculator.CalculateInventory`)
- **Chronological Ordering**: All transactions are sorted ascending by `Transaction.Date` before processing.
- **Per-Transaction Processing Order**:
  1. **Inflows (`AmountReceived > 0` and `ToAssetId != null`)**:
     - Computes `toAssetPrice = tx.GetToAssetPrice(currency) ?? 0`.
     - If `tx.Type.GeneratesTaxableIncome` (`Reward`), realizes `rewardProfit = AmountReceived * toAssetPrice` on `pt.ProfitLoss` and adds to `realizedPLTracker[toAssetId]`.
     - Enqueues FIFO lot `{ Quantity = AmountReceived, Price = toAssetPrice }`.
     - If `tx.Type.TriggersWashSale` (`Swap`), evaluates `CheckWashSale(...)` for `toAssetId`.
  2. **Fee Outflows (`Fee > 0` and `FeeAssetId` non-empty)** — *processed after inflows on the same transaction so a fee paid in `ToAsset` can consume the just-received lot*:
     - Dequeues FIFO lots for `FeeAssetId` (`totalCostBasis`).
     - Adds `totalCostBasis` to `costBasisSoldTracker[feeAssetId]`.
     - If `tx.Type.IsTaxableEvent` (`Swap`, `Reward`, `Loss`), realizes `pl = -totalCostBasis` (note: `FeeAssetPrice` is not used in `pl`; fees on `Deposit` / `Withdrawal` yield `pl = 0`).
  3. **Primary Outflows (`Type.RequiresFromAsset` and `AmountSpent > 0`)**:
     - Dequeues FIFO lots for `FromAssetId` (`totalCostBasis`).
     - If `!isFee && tx.Type.RequiresSpotPrice && !exitPrice.HasValue`, returns `0` immediately after dequeueing FIFO lots (skipping `costBasisSoldTracker`, `ProfitLoss`, and wash-sale candidate tracking).
     - Adds `totalCostBasis` to `costBasisSoldTracker[fromAssetId]`.
     - If `tx.Type.IsTaxableDisposal` (`Swap`, `Loss`):
       - `proceeds = tx.Type.ProceedsAreZero ? 0 : amountToConsume * exitPrice.GetValueOrDefault()`
       - `pl = proceeds - totalCostBasis`
       - Accumulates into `pt.ProfitLoss` and `realizedPLTracker[fromAssetId]`.
- **Insufficient Inventory Handling**:
  - Missing/empty FIFO queue sets `pt.Error = "Insufficient inventory for {symbol}. Needed {amountToConsume}."` and returns `0`.
  - Partial queue sets `pt.Error = "Insufficient inventory for {symbol}. Missing {remaining}, used {amountToConsume - remaining}."`. (Note: a primary outflow error on the same transaction overwrites an earlier fee error.)

### Wash-Sale Detection Rules (`InventoryCalculator`)
- **Constant**: `monthsLimit = 2` (2 calendar months).
- **Trigger Scope**: Only `TransactionType.Swap` has `TriggersWashSale == true`. (`Loss` transactions have `TriggersWashSale == false` and are not added as wash-sale loss candidates.)
- **Candidate Registration**: Any primary `Swap` disposal (`!isFee`) realizing `pl < 0` is added to `lossCandidates[fromAssetId]`.
- **Forward-Only 2-Month Window**: When a subsequent `Swap` acquires `toAssetId`, `CheckWashSale` scans unflagged candidates for the same `assetId` where:
  ```text
  purchaseDate > candidate.Date && purchaseDate <= candidate.Date.AddMonths(2)
  ```
- **Flagging Only (Non-Mutating)**:
  - Marks `candidate.ProcessedTransaction.IsLossDisallowed = true`.
  - Sets `candidate.ProcessedTransaction.DisallowedByTransactionId = currentTransaction.Id`.
  - Appends `candidate.TransactionId` to `currentTransaction.DisallowsPreviousLosses`.
  - Does **not** perform quantity-proportional matching, lookback before the sale, or cost-basis / `ProfitLoss` / `realizedPLTracker` mutation.

### Annual Aggregation (`GetPortfolioReportQueryHandler`)
- Always computes inventory in `FiatCurrency.TaxCurrency` (`EUR`).
- Groups processed transactions by `Transaction.Date.Year` descending (`YearSummaryDto`):
  - `DisallowedLosses`: sum of `Math.Abs(ProfitLoss.Value)` where `IsLossDisallowed && ProfitLoss < 0`.
  - `TotalGains`: sum of `ProfitLoss.Value` where `!IsLossDisallowed && ProfitLoss > 0`.
  - `TotalLosses`: sum of `Math.Abs(ProfitLoss.Value)` where `!IsLossDisallowed && ProfitLoss < 0`.
  - `NetPL`: `TotalGains - TotalLosses` (excludes disallowed losses).
  - `ErrorCount`: count of transactions where `Error != null`.

## 3. End-to-End Flow

```mermaid
sequenceDiagram
    participant UI as TaxReportComponent
    participant API as PortfolioController
    participant Handler as GetPortfolioReportQueryHandler
    participant Inv as InventoryCalculator

    UI->>API: GET /api/Portfolio/tax-report
    API->>Handler: Send(GetPortfolioReportQuery)
    Handler->>Inv: CalculateInventory(transactions, EUR)
    Inv-->>Handler: PortfolioReport (Transactions + Holdings)
    Handler->>Handler: Group by Year -> YearSummaries
    Handler-->>API: PortfolioReportDto (ReportingCurrency = "EUR")
    API-->>UI: 200 OK (Auto-selects latest year)
```

## 4. Technical Touchpoints

### Backend
- **Endpoints**:
  - `GET /api/Portfolio/tax-report` (`PortfolioController`) → `GetPortfolioReportQuery`
  - `GET /api/Transaction/processed?currency={string?}` (`TransactionController`) → `GetProcessedTransactionsQuery` (defaults to `TaxCurrency` `EUR` if omitted)
  - `GET /api/Transaction/{id}/processed` → `GetProcessedTransactionByIdQuery` (always `EUR`)
- **Domain**: `InventoryCalculator`, `ProcessedTransaction`, `PortfolioReport`, `AssetHolding`, `TransactionType`
- **DTOs**: `PortfolioReportDto`, `YearSummaryDto`, `ProcessedTransactionDto`, `AssetHoldingDto`

### Frontend
- **Route**: `/tax-report` (`TaxReportComponent` in `src/Portfolio.Client/src/app/features/tax-report/tax-report.component.ts`)
- **UI Features**:
  - Clickable Year Summary cards (auto-selects `yearSummaries[0].year`, or `"Show all"` aggregates across all years).
  - 4-cell KPI strip (`Total Gains`, `Total Losses`, `Net P/L`, `Disallowed`).
  - Tax events table (`Date`, `Type`, `Event`, `Spot Price`, `Realized P/L`, `Status`).
  - Clicking the wash-sale `block` icon scrolls/highlights `#tx-{disallowedByTransactionId}` if visible in the active year filter, or opens `WashSaleDetailsDialogComponent` (`width: '600px'`) comparing Original Sale vs. Triggering Repurchase in `reportCurrency`.

## 5. Configuration, Errors & Known Gaps

- **Known Limitations / Technical Debt**:
  - `ProcessedTransaction.TotalLossAmount` is declared on the value object and DTO, but `InventoryCalculator` does not populate it.
  - Wash-sale detection uses a strict 2-month forward window on `Swap` acquisitions only (no 30-day lookback, no quantity proration, and no automatic cost-basis adjustment added to the repurchased lot — although `WashSaleDetailsDialogComponent` states the disallowed loss is added to the repurchased asset's cost basis).
  - If an `ExitPrice` is missing on a taxable disposal requiring spot price, `InventoryCalculator` still dequeues the FIFO inventory lots before short-circuiting P&L to `0`.
