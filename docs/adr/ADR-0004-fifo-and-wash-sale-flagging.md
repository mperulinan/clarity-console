# ADR-0004: FIFO Cost Basis & Non-Mutating Wash-Sale Flagging

- **Status**: `Accepted`
- **Date**: `2026-12-18`
- **Related Features**: [Tax Reporting & Wash Sales](../features/tax-reporting-and-wash-sales.md), [Portfolio Dashboard](../features/portfolio-dashboard.md)

## Context

Calculating realized gains/losses and remaining asset cost basis requires a deterministic lot-consumption method and a clear rule for identifying wash-sale events across taxable disposals without introducing fragile stateful side effects into stored `Transaction` entities.

## Decision

1. **On-Demand Chronological FIFO (`InventoryCalculator`)**: Rather than persisting mutable running lot balances on `Asset` or `Transaction`, `InventoryCalculator.CalculateInventory(transactions, currency)` sorts all transactions chronologically by `Date` and replays inflows/outflows through a per-asset FIFO queue (`Queue<InventoryEntry>`).
2. **Same-Transaction Fee Ordering**: On any transaction, inflows (`AmountReceived`) are enqueued *before* fee outflows (`Fee`), allowing a fee denominated in `ToAsset` to consume the just-acquired lot. Fees on taxable events (`Swap`, `Reward`, `Loss`) realize `-totalCostBasis`; fees on non-taxable transfers (`Deposit`, `Withdrawal`) consume cost basis without generating realized P/L.
3. **2-Month Forward Wash-Sale Flagging**: Only `Swap` disposals realizing a net loss (`!isFee && pl < 0`) are registered as loss candidates. A subsequent `Swap` acquiring the same `AssetId` within `(candidate.Date, candidate.Date.AddMonths(2)]` flags the prior transaction with `IsLossDisallowed = true`, sets `DisallowedByTransactionId`, and records the link in `DisallowsPreviousLosses`—without mutating FIFO lot cost basis or altering `ProfitLoss` on the `ProcessedTransaction`. `GetPortfolioReportQueryHandler` excludes `IsLossDisallowed` losses from `TotalLosses`/`NetPL` and surfaces them separately in `YearSummaryDto.DisallowedLosses`.

## Alternatives Considered

- **Persisting running average cost / FIFO lots in SQL Server**: Rejected because editing or deleting a historical transaction would require cascading recalculations across all subsequent transactions.
- **Adjusting repurchased lot cost basis automatically for wash sales**: Deferred; the current design flags disallowed losses cleanly for fiscal reporting (`YearSummaries`) and inspection (`WashSaleDetailsDialogComponent`) without complicating FIFO lot splitting or partial quantity proration.

## Consequences

### Positive
- Editing, inserting backdated, or deleting transactions automatically produces consistent historical P&L and holdings on the next read.
- Wash-sale links (`DisallowedByTransactionId` / `DisallowsPreviousLosses`) are bidirectional and inspectable in both the ledger and tax report UI.

### Negative / Trade-offs
- Inventory is recomputed across all transactions per query (acceptable for personal portfolio volumes, though not pre-aggregated).
- Current wash-sale implementation checks a forward-only 2-month window on `Swap` acquisitions without 30-day lookback, quantity proration, or automatic cost-basis transfer onto the replacement lot.

### Guardrails & Reversal Conditions
- Revisit on-demand full replay only if transaction volume causes measurable query latency.
- If automatic cost-basis adjustment or partial-quantity wash-sale matching is introduced in the future, supersede this ADR and align `WashSaleDetailsDialogComponent` copy with the exact implemented math.
