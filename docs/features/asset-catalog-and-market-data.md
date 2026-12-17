# Feature: Asset Catalog & Market Data

- **Status**: `Active`
- **Owner / Area**: `Full-Stack`
- **Last Verified**: `2026-12-13`
- **Related ADRs**: [ADR-0001](../adr/ADR-0001-clean-architecture-and-cqrs.md), [ADR-0005](../adr/ADR-0005-multi-provider-market-data-and-caching.md)

## 1. Purpose & User Value

Enables searching, registering, and pricing assets across cryptocurrencies, stocks, ETFs, and fiat currencies using external market data providers, while reducing API latency and quota consumption via multi-tier in-memory caching and periodic catalog synchronization.

## 2. Business Rules & Domain Invariants

### Asset Types & Provider Routing (`AssetType` & `ServiceCollectionExtensions`)
| `AssetType` | `RequiresMarketData` | Price Provider (Keyed DI) | Search & Catalog Provider | Logo Provider (`IAssetLogoProvider`) |
| :--- | :--- | :--- | :--- | :--- |
| `Crypto` (`"CRYPTO"`) | `true` | `CoinGeckoProvider` | `CoinGeckoProvider` | No (uses CoinGecko image metadata) |
| `Stock` (`"STOCK"`) | `true` | `TwelveDataProvider` | `TwelveDataProvider` | `TwelveDataProvider` |
| `Etf` (`"ETF"`) | `true` | `TwelveDataProvider` | `TwelveDataProvider` | `TwelveDataProvider` |
| `Fiat` (`"FIAT"`) | `false` | `FrankfurterExchangeRateProvider` (via `AssetMarketDataService`) | Local DB only | Seeded static icon |
| `Other` (`"OTHER"`) | `false` | None (`0m` price) | Local DB only | None |

### Asset Search Ranking (`AssetSearchService.SearchAsync`)
- **Minimum External Query Length**: `ExternalSearchMinLength = 2` characters. Queries shorter than 2 characters search local DB assets only.
- **Parallel Fan-Out & Deduplication**: Queries local assets (`IAssetRepository.GetAllAsync`), fans out via `Task.WhenAll` to all `IAssetSearchProvider` implementations (`CoinGeckoProvider`, `TwelveDataProvider`), counts transaction usage (`FromAssetId`, `ToAssetId`, `FeeAssetId`), and deduplicates external hits against local `ExternalId`s.
- **4-Tier Ranking Order**:
  1. Local assets with `TransactionCount > 0` (exact symbol match first, then `TransactionCount` descending).
  2. Exact symbol matches (local unused + external), ordered by `MarketCapRank ?? int.MaxValue`.
  3. Remaining local assets (alphabetical by `Name`).
  4. Remaining external assets, ordered by `MarketCapRank ?? int.MaxValue`.

### Asset Sync & Logo Resolution (`SyncAssetCommandHandler`)
- Non-market assets (`!RequiresMarketData`, e.g., `Fiat`) resolve from local DB by `Type` + `Symbol` (case-insensitive) or throw `InvalidOperationException`.
- Market assets require a non-whitespace `ExternalId`. If an existing asset already has a non-empty `ImageUrl`, it is returned immediately; otherwise `IAssetLogoProvider` (`TwelveDataProvider` for `Stock`/`Etf`) is queried when `ImageUrl` is missing, and the asset is persisted via `IAssetSynchronizationService.SynchronizeCatalogAsync`.

### Caching Policies (`IMemoryCache` Decorators)
- **Live Spot Prices (`AssetPriceCacheService.GetPricesAsync`)**:
  - Key: `AssetPrice_{id}_{currency.Value}`.
  - Checks cache per asset, batches only misses to `innerProvider.GetPricesAsync`, and caches returned prices for **`5 minutes`**.
- **Historical Spot Prices (`AssetPriceCacheService.GetHistoricalPriceAsync`)**:
  - Key: `AssetPrice_{externalId}_{currency.Value}_{date:yyyyMMdd}`.
  - Same-day (`date.Date == DateTime.UtcNow.Date`) cached for **`15 minutes`**; past dates cached for **`30 days`** with **`CacheItemPriority.High`**. `null` responses are not cached.
- **Asset Search (`AssetSearchCacheService.SearchAssetsAsync`)**:
  - Key: `AssetSearch_{providerName}_{query.Trim().ToLowerInvariant()}`.
  - Caches **only non-empty** results (`freshResults.Count > 0`) for **`24 hours`** so transient API errors/rate limits do not poison the cache.

### Periodic Catalog Synchronization (`AssetCatalogSyncBackgroundService`)
- Runs immediately on startup, then every **`12 hours`**.
- Fetches top `250` assets per `AssetType` from each `IAssetCatalogProvider` (`CoinGeckoProvider` for `Crypto`; `TwelveDataProvider` randomly shuffles NASDAQ `Common Stock` / NYSE `ETF` lists), plus existing DB assets via `GetAssetsByExternalIdsAsync` (supported by CoinGecko; no-op in Twelve Data), and updates `Symbol`, `Name`, and `ImageUrl` via `AssetSynchronizationService`.

## 3. End-to-End Flow

```mermaid
sequenceDiagram
    participant UI as AssetSearchDialogComponent
    participant API as AssetController
    participant Search as AssetSearchService
    participant Cache as AssetSearchCacheService
    participant Providers as CoinGecko / TwelveData

    UI->>API: GET /api/Asset/search?query=btc
    API->>Search: SearchAsync("btc")
    Search->>Cache: Fan-out SearchAssetsAsync("btc")
    alt Cache miss
        Cache->>Providers: HTTP Search
        Providers-->>Cache: Results
        Note over Cache: Cache 24h only if Count > 0
    end
    Search->>Search: Deduplicate & 4-tier rank
    Search-->>API: IEnumerable<AssetDto>
    API-->>UI: Ranked Search Results
    UI->>API: POST /api/Asset/sync (when selected asset has no DB Id or ImageUrl)
    API-->>UI: Persisted AssetDto with Guid Id
```

## 4. Technical Touchpoints

### Backend
- **Endpoints (`AssetController`)**:
  - `GET /api/Asset` → `GetAssetsQuery`
  - `GET /api/Asset/search?query={string}&type={string?}` → `SearchAssetsQuery`
  - `POST /api/Asset/sync` → `SyncAssetCommand`
  - `GET /api/Asset/{id:guid}/price?fiatCurrency={string}&date={DateTime?}` → `GetAssetSpotPriceQuery` (returns `404` if null, else `decimal`)
- **Application Services**: `AssetSearchService`, `AssetSynchronizationService`, `AssetTypeParser`
- **Infrastructure**: `KeyedAssetPriceProviderFactory`, `AssetPriceCacheService`, `AssetSearchCacheService`, `CoinGeckoProvider`, `TwelveDataProvider`, `AssetRepository` (`IAssetRepository`), `AssetCatalogSyncBackgroundService`

### Frontend
- **Components**:
  - `AssetSelectorComponent` (`src/Portfolio.Client/src/app/shared/components/asset-selector/`)
  - `AssetSearchDialogComponent` (`debounceTime(300)`, min 2 chars, calls `syncAsset` on selection if `id` is empty/zero-Guid or `!imageUrl`)
  - `AssetAvatarComponent`, `AssetChipComponent`

## 5. Configuration, Errors & Known Gaps

- **Configuration / User Secrets**:
  - `CoinGecko:BaseUrl` (`"https://api.coingecko.com/api/v3/"`), `CoinGecko:ApiKey` (header/query `x_cg_demo_api_key`)
  - `TwelveData:BaseUrl` (`"https://api.twelvedata.com/"`), `TwelveData:ApiKey` (query `apikey`)
- **Error Handling**: Providers catch HTTP/deserialization exceptions, log them, and return empty collections or `null` instead of crashing requests.
- **Known Limitations / Technical Debt**:
  - No explicit HTTP retry policy (e.g., Polly) or client-side rate-limit throttling is configured for CoinGecko or Twelve Data.
  - `TwelveDataProvider.GetPricesAsync` returns USD prices regardless of the requested `FiatCurrency`, and `TwelveDataProvider.GetAssetsByExternalIdsAsync` returns an empty list (existing stocks/ETFs are not refreshed individually during the 12h catalog job unless randomly sampled in `GetTopAssetsAsync`).
  - `TwelveDataProvider.SearchAssetsAsync` maps `InstrumentTypeMap` entries for `Stock`, `Etf`, and `Crypto`, and returns `MarketCapRank = null`.
