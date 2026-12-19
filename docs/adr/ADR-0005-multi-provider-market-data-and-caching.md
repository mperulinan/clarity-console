# ADR-0005: Keyed Multi-Provider Market Data & Selective Caching

- **Status**: `Accepted`
- **Date**: `2026-12-18`
- **Related Features**: [Asset Catalog & Market Data](../features/asset-catalog-and-market-data.md), [Portfolio Dashboard](../features/portfolio-dashboard.md)

## Context

Clarity Console tracks heterogeneous asset classes (cryptocurrencies, equities/ETFs, and fiat currencies) that no single free-tier market API covers well. External APIs (CoinGecko demo tier, Twelve Data free tier) also enforce strict rate limits and occasionally return empty payloads or error objects on transient failures.

## Decision

1. **Provider Specialization & Keyed DI**:
   - `CoinGeckoProvider` handles `AssetType.Crypto` (`simple/price`, `coins/{id}/history`, `coins/markets`, `search`).
   - `TwelveDataProvider` handles `AssetType.Stock` and `AssetType.Etf` (`price`, `time_series`, `symbol_search`, `logo`, `stocks`/`etf`), plus `symbol_search` crypto matches.
   - `FrankfurterExchangeRateProvider` handles `AssetType.Fiat` spot and historical rates.
   - `ServiceCollectionExtensions.AddMarketDataProviders` registers `IAssetPriceProvider` as keyed scoped services by `AssetType.Value` (`"CRYPTO"`, `"STOCK"`, `"ETF"`), resolved via `KeyedAssetPriceProviderFactory`.
2. **Decorator Caching (`IMemoryCache`)**:
   - `AssetPriceCacheService` decorates each keyed `IAssetPriceProvider`: caches live prices for **`5 minutes`**, same-day historical prices for **`15 minutes`**, and past historical prices for **`30 days`** (`CacheItemPriority.High`). `null` responses are never cached.
   - `AssetSearchCacheService` decorates each `IAssetSearchProvider`: caches search queries for **`24 hours`**, **only when `freshResults.Count > 0`**, preventing transient errors or rate limits from poisoning search results.
3. **4-Tier Search & Background Catalog Refresh**: `AssetSearchService` combines local DB assets with parallel external search (when `query.Length >= 2`) and ranks used local assets and exact symbol matches first. `AssetCatalogSyncBackgroundService` refreshes top 250 catalog entries every `12 hours`.

## Alternatives Considered

- **Single unified market data vendor**: Rejected due to coverage gaps between crypto tokens and traditional equities/ETFs on free API tiers.
- **Caching empty search results or null historical prices**: Rejected (explicitly fixed in commit `864905e`) because transient API error payloads caused 24-hour search blackouts.

## Consequences

### Positive
- Adding a new asset class or swapping a price provider only requires registering a keyed `IAssetPriceProvider` for that `AssetType`.
- Historical price lookups after initial entry hit `IMemoryCache` for 30 days, dramatically reducing external quota usage.
- Search remains responsive for already-used assets even when external providers fail.

### Negative / Trade-offs
- `IMemoryCache` is process-local (acceptable for single-instance IIS/Docker hosting, not shared across scaled-out instances).
- `TwelveDataProvider.GetPricesAsync` returns USD prices regardless of the requested `FiatCurrency`, relying on `DefaultDisplayCurrency = USD`.

### Guardrails & Reversal Conditions
- Never cache empty search lists (`Count == 0`) or `null` price responses.
- Keep `IAssetSearchProvider` and `IAssetPriceProvider` decorators transparent so handlers remain unaware of caching.
