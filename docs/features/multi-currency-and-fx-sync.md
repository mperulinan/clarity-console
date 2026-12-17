# Feature: Multi-Currency & FX Synchronization

- **Status**: `Active`
- **Owner / Area**: `Full-Stack`
- **Last Verified**: `2026-12-13`
- **Related ADRs**: [ADR-0002](../adr/ADR-0002-smart-enums-for-domain-models.md), [ADR-0003](../adr/ADR-0003-dual-currency-price-and-async-fx.md)

## 1. Purpose & User Value

Supports recording transactions in either `USD` or `EUR` while normalizing valuations across both currencies for dual reporting: tax compliance in `EUR` (`TaxCurrency`) and portfolio performance metrics in `USD` (`DefaultDisplayCurrency`). Missing exchange-rate conversions are enriched asynchronously without blocking API writes.

## 2. Business Rules & Domain Invariants

### Supported Currencies (`FiatCurrency` SmartEnum)
- **`USD`**: `Id = 0200F65C-EA84-4ED6-B1C0-EB36527F11ED`, `Symbol = "USD"`, `DefaultDisplayCurrency`.
- **`EUR`**: `Id = 2574E866-B50C-41EA-9293-CE8964AEFCD2`, `Symbol = "EUR"`, `TaxCurrency`.
- **Database Seeding & Startup Sync**: `AssetConfiguration` seeds `USD` and `EUR` via `Asset.CreateForSeeding(...)`, and `WebApplicationExtensions.SyncFiatAssetMetadata()` synchronizes `Symbol`, `Name`, and `ImageUrl` for `AssetType.Fiat` rows synchronously on API startup.
- **Display Currency Alignment Guardrail**: Changing `DefaultDisplayCurrency` away from `USD` requires implementing FX conversion inside `PortfolioMetricsCalculator` / `GetPortfolioMetricsQueryHandler` (per code documentation guardrail).

### `Price` Value Object & Derived Rate Rules (`src/Portfolio.Domain/ValueObjects/Price.cs`)
- Fields: `USD` (`decimal?`), `EUR` (`decimal?`), `InputCurrency` (`FiatCurrency?`).
- `IsIncomplete => !USD.HasValue || !EUR.HasValue`.
- `Transaction.HasIncompleteExchangeRates => SpotPrice.IsIncomplete || (FeePrice != null && FeePrice.IsIncomplete)`.
- **`WithDerivedRate(decimal usdEurRate)`**:
  - Returns `this` unchanged if `InputCurrency == null || usdEurRate <= 0`.
  - If `InputCurrency == USD` and `USD.HasValue`: sets `EUR = USD.Value * usdEurRate` (overwriting `EUR`).
  - If `InputCurrency == EUR` and `EUR.HasValue`: sets `USD ??= EUR.Value / usdEurRate` (populates `USD` only when `null`).
- **Implied `ToAsset` Price (`Transaction.GetToAssetPrice(currency)`)**:
  - When `!Type.RequiresFromAsset` (`Deposit`, `Reward`): returns `SpotPrice.GetPrice(currency)`.
  - When `Type` is `Swap` (`RequiresFromAsset && RequiresToAsset`): derives unit price of `ToAsset` from `AmountSpent * GetFromAssetPrice(currency) / AmountReceived` (or `null` if `AmountReceived == 0` or `fromPrice` missing).

### Historical FX Rules (`FrankfurterExchangeRateProvider`)
- **Latest Rate**: `GET {BaseUrl}latest?from={FROM}&to={TO}` (returns `1.0m` if `from == to`).
- **Historical Date Guard**: `GetUsdEurRateAsync(date)` and `GetEurUsdRateAsync(date)` throw `NotSupportedException` when `date.Date >= TimeProvider.GetUtcNow().Date`, because Frankfurter historical rates for today or future dates are not yet finalized.
- **Resilience**: `CalculateExchangeRatesCommandHandler` and `SyncTransactionExchangeRateCommandHandler` catch `NotSupportedException` and general exceptions cleanly so today's transactions are safely retried on the next scheduled 8-hour sync cycle.

## 3. End-to-End Flow

```mermaid
sequenceDiagram
    participant Handler as Add/UpdateTransactionHandler
    participant Queue as IBackgroundTaskQueue
    participant Worker as QueuedHostedService
    participant FX as FrankfurterExchangeRateProvider
    participant Cron as ExchangeRateSyncBackgroundService

    Handler->>Queue: Enqueue SyncTransactionExchangeRateCommand(txId)
    Worker->>Queue: Dequeue command
    Worker->>FX: GetUsdEurRateAsync(tx.Date)
    alt Date < UtcToday
        FX-->>Worker: usdEurRate
        Worker->>Worker: tx.UpdateExchangeRates(rate) & SaveChanges
    else Date >= UtcToday (NotSupportedException)
        FX-->>Worker: Skip without failing
    end
    loop Every 8 hours (and at startup)
        Cron->>FX: Batch backfill all transactions with HasIncompleteExchangeRates
    end
```

## 4. Technical Touchpoints

### Backend
- **Endpoints (`AssetController`)**:
  - `GET /api/Asset/fiat-currencies` → `GetFiatCurrenciesQuery`
  - `GET /api/Asset/tax-currency` → `GetTaxCurrencyQuery`
  - `GET /api/Asset/default-currency` → `GetDefaultDisplayCurrencyQuery`
- **CQRS Commands**: `SyncTransactionExchangeRateCommand`, `CalculateExchangeRatesCommand`
- **Background Infrastructure**: `BackgroundTaskQueue` (`Channel.CreateUnbounded<IRequest>`), `QueuedHostedService`, `ExchangeRateSyncBackgroundService` (runs on startup, then delays `8 hours`)
- **External Provider**: `FrankfurterExchangeRateProvider` (`IExchangeRateProvider`)
- **Persistence (`TransactionConfiguration`)**: `SpotPrice` mapped via `ComplexProperty`, `FeePrice` mapped via optional `OwnsOne`, `UsdEurExchangeRate` stored as `decimal(18, 8)`.

### Frontend
- **Service**: `CurrencyService` (`src/Portfolio.Client/src/app/services/currency.service.ts`) exposing `supportedCurrencies`, `taxCurrency`, and `defaultCurrency` signals.
- **Initialization**: Loaded at bootstrap via `provideAppInitializer(() => inject(CurrencyService).initialize())` using `forkJoin` on the three currency endpoints.

## 5. Configuration, Errors & Known Gaps

- **Configuration**: `Frankfurter:BaseUrl` in `appsettings.json` (defaults to `"https://api.frankfurter.app/"`). No API key required.
- **Error Handling**: `FrankfurterExchangeRateProvider` throws `InvalidOperationException` if HTTP calls fail or the target currency key is absent; `NotSupportedException` is thrown for today/future dates and gracefully ignored by sync handlers.
- **Known Limitations / Technical Debt**:
  - Same-day transactions remain with `HasIncompleteExchangeRates == true` until the next `ExchangeRateSyncBackgroundService` run after UTC midnight (causing `TransactionsComponent` to poll up to 3 times on initial save and then rely on background backfill).
