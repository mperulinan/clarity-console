# ADR-0002: Ardalis.SmartEnum for Rich Domain Types

- **Status**: `Accepted`
- **Date**: `2026-12-18`
- **Related Features**: [Transactions & Ledger](../features/transactions-and-ledger.md), [Multi-Currency & FX Sync](../features/multi-currency-and-fx-sync.md), [Tax Reporting & Wash Sales](../features/tax-reporting-and-wash-sales.md)

## Context

Core domain concepts (`TransactionType`, `AssetType`, `FiatCurrency`) carry domain behavior and metadata beyond simple integer identifiers—such as whether a transaction requires a `FromAsset`, `ToAsset`, or spot price, whether it triggers wash-sale checks or generates taxable income, whether an asset type requires live market data, and seeded GUIDs/icons for supported fiat currencies.

## Decision

Model `TransactionType`, `AssetType`, and `FiatCurrency` in `src/Portfolio.Domain/Enums/` as `Ardalis.SmartEnum<TEnum, string>` classes rather than standard C# `enum`s:

- **`TransactionType`**: Encapsulates `RequiresFromAsset`, `RequiresToAsset`, `TriggersWashSale`, `GeneratesTaxableIncome`, `IsTaxableDisposal`, `ProceedsAreZero`, plus computed `IsTaxableEvent` and `RequiresSpotPrice`.
- **`AssetType`**: Encapsulates `RequiresMarketData` and `IsCrypto()`.
- **`FiatCurrency`**: Encapsulates fixed seeded `Guid Id`, `Symbol`, `ImageUrl`, `TaxCurrency` (`EUR`), `DefaultDisplayCurrency` (`USD`), `Parse(...)`, `FromIdOrDefault(...)`, and `ToPrice()`.
- **Persistence & Serialization**: EF Core maps SmartEnums to `nvarchar(50)` / `nvarchar(10)` string values (`AssetConfiguration`, `TransactionConfiguration`), and ASP.NET Core configures `SmartEnumValueConverter<TransactionType, string>` in `ServiceCollectionExtensions.AddApiServices`.

## Alternatives Considered

- **Standard C# `enum` + switch statements**: Rejected because tax rules, leg requirements, and market-data flags would be scattered across `InventoryCalculator`, `Transaction`, `TransactionPriceResolver`, and `AssetMarketDataService`.
- **Database lookup tables for types**: Rejected because tax-event semantics and fiat parity rules are compiled domain invariants, not dynamic user-editable data.

## Consequences

### Positive
- Eliminates `switch` duplication across domain services; adding or inspecting a transaction type's tax rules is self-contained in `TransactionType.cs`.
- Database columns store human-readable string codes (`"SWAP"`, `"CRYPTO"`, `"eur"`) instead of fragile numeric enum ordinals.

### Negative / Trade-offs
- Requires explicit EF Core value converters (`HasConversion`) and `Ardalis.SmartEnum.SystemTextJson` converter registration at the API boundary.
- `FiatCurrency.List` is coupled to fixed seeded `Guid` IDs in `AssetConfiguration` and `WebApplicationExtensions.SyncFiatAssetMetadata()`.

### Guardrails & Reversal Conditions
- Whenever adding a new `TransactionType`, define all 6 behavioral flags explicitly and verify `InventoryCalculator` and `TransactionPriceResolver` handle the combination.
- Never change `FiatCurrency.USD.Id` or `FiatCurrency.EUR.Id`, as existing database `Asset` rows and migrations depend on those GUIDs.
