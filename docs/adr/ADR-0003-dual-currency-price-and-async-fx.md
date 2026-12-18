# ADR-0003: Dual-Currency `Price` Value Object & Async FX Sync

- **Status**: `Accepted`
- **Date**: `2026-12-18`
- **Related Features**: [Multi-Currency & FX Sync](../features/multi-currency-and-fx-sync.md), [Portfolio Dashboard](../features/portfolio-dashboard.md), [Tax Reporting & Wash Sales](../features/tax-reporting-and-wash-sales.md)

## Context

Clarity Console serves two distinct currency needs simultaneously:
1. Tax compliance reporting in `EUR` (`FiatCurrency.TaxCurrency`).
2. Portfolio performance display in `USD` (`FiatCurrency.DefaultDisplayCurrency`).

Users also enter transactions in either `USD` or `EUR`, and may enter a transaction on the same UTC day before historical FX rates from Frankfurter are finalized. Previously, prices and derived currencies were handled as separate nullable decimals (`DerivedPrices`), duplicating resolution logic across entities and handlers.

## Decision

1. **`Price` Value Object (`src/Portfolio.Domain/ValueObjects/Price.cs`)**: Encapsulates `(decimal? USD, decimal? EUR, FiatCurrency? InputCurrency)` with `IsIncomplete`, `WithDerivedRate(usdEurRate)`, and `GetPrice(currency)`. Mapped in EF Core via `ComplexProperty` for `Transaction.SpotPrice` and optional `OwnsOne` for `Transaction.FeePrice`.
2. **Centralized Resolution (`TransactionPriceResolver`)**: Both `Transaction` creation and `Transaction.Update` flow through `SetCoreDetails`, resolving implicit fiat parity (`1m`) and implied counterparty fiat disposal prices identically.
3. **Non-Blocking Async FX Enrichment**: `AddTransactionCommandHandler` and `UpdateTransactionCommandHandler` persist the transaction immediately with `UsdEurExchangeRate = null` and enqueue `SyncTransactionExchangeRateCommand` onto `IBackgroundTaskQueue` (`Channel.CreateUnbounded<IRequest>`), processed by `QueuedHostedService`.
4. **Resilient Scheduled Backfill**: `FrankfurterExchangeRateProvider` throws `NotSupportedException` for today or future dates (`date.Date >= utcNow.Date`). `ExchangeRateSyncBackgroundService` runs at startup and every `8 hours` to backfill all transactions where `HasIncompleteExchangeRates` is true.
5. **Currency Role Split**: `GetPortfolioReportQueryHandler` computes tax reports in `TaxCurrency` (`EUR`), while `GetPortfolioMetricsQueryHandler` computes metrics in `DefaultDisplayCurrency` (`USD`).

## Alternatives Considered

- **Synchronous FX API lookup during `POST/PUT /api/Transaction`**: Rejected because external Frankfurter latency or same-day rate unavailability (`NotSupportedException`) would slow down or block saving transactions.
- **Single-currency storage with on-the-fly FX conversion at read time**: Rejected because fetching historical FX rates for hundreds of transactions on every dashboard/report request would cause excessive external API calls and latency.

## Consequences

### Positive
- Transaction writes remain fast and resilient to external FX outages or same-day rate unavailability.
- Historical transactions carry persisted `USD` and `EUR` prices plus `UsdEurExchangeRate` (`decimal(18, 8)`) for fast, deterministic inventory calculations.
- Unified `SetCoreDetails` + `TransactionPriceResolver` guarantees create and update enforce identical pricing invariants.

### Negative / Trade-offs
- Newly created same-day transactions temporarily have `HasIncompleteExchangeRates == true` in the non-input currency until the next `ExchangeRateSyncBackgroundService` run after UTC midnight (requiring `TransactionsComponent` to poll briefly on save).
- `DefaultDisplayCurrency` (`USD`) is coupled to `PortfolioMetricsCalculator` (which does not convert currencies internally).

### Guardrails & Reversal Conditions
- Do not change `FiatCurrency.DefaultDisplayCurrency` from `USD` without adding explicit FX conversion to `PortfolioMetricsCalculator` / `GetPortfolioMetricsQueryHandler` (and aligning `TwelveDataProvider.GetPricesAsync`).
- Preserve `FeePrice` as an optional owned entity (`OwnsOne`) in `TransactionConfiguration` when altering `Price`.
