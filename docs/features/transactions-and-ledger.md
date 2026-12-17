# Feature: Transactions & Ledger

- **Status**: `Active`
- **Owner / Area**: `Full-Stack`
- **Last Verified**: `2026-12-13`
- **Related ADRs**: [ADR-0001](../adr/ADR-0001-clean-architecture-and-cqrs.md), [ADR-0002](../adr/ADR-0002-smart-enums-for-domain-models.md), [ADR-0003](../adr/ADR-0003-dual-currency-price-and-async-fx.md), [ADR-0006](../adr/ADR-0006-angular-signals-and-clarity-design-system.md)

## 1. Purpose & User Value

Provides full CRUD lifecycle management for financial transactions (`Deposit`, `Withdrawal`, `Swap`, `Reward`, `Loss`) across crypto, stocks, ETFs, and fiat currencies, along with an auditable ledger table showing realized P/L, wash-sale flags, inventory errors, and automatic spot-price lookup.

## 2. Business Rules & Domain Invariants

### Transaction Types & Required Legs (`TransactionType` SmartEnum)
| Code | Name | `RequiresFromAsset` | `RequiresToAsset` | `RequiresSpotPrice` | `IsTaxableDisposal` | `GeneratesTaxableIncome` | `ProceedsAreZero` | `TriggersWashSale` |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `DEPOSIT` | Deposit | No | Yes | No | No | No | No | No |
| `WITHDRAWAL` | Withdrawal | Yes | No | No | No | No | No | No |
| `SWAP` | Swap | Yes | Yes | Yes | Yes | No | No | Yes |
| `REWARD` | Reward | No | Yes | Yes | No | Yes | No | No |
| `LOSS` | Loss | Yes | No | No | Yes | No | Yes | No |

### Domain Validation Invariants (`Transaction.ValidateInvariants` & `TransactionPriceResolver`)
- **No Future Dates**: `date > DateTime.UtcNow` throws `ArgumentException("Transaction date cannot be in the future.", nameof(date))`.
- **Asset Leg Consistency**: `FromAssetId` must be non-null if and only if `Type.RequiresFromAsset`; `ToAssetId` must be non-null if and only if `Type.RequiresToAsset`.
- **Tax-Currency Restriction on Fiat Transfers**:
  - `Deposit` requires `ToAssetId` to resolve to `FiatCurrency.TaxCurrency` (`EUR`).
  - `Withdrawal` requires `FromAssetId` to resolve to `FiatCurrency.TaxCurrency` (`EUR`).
- **Spot Price Resolution (`TransactionPriceResolver.ResolveSpotPrice`)**:
  1. Primary priced asset is `FromAssetId` when `RequiresFromAsset` is true, else `ToAssetId`.
  2. **Implicit Fiat Parity**: If the priced asset is a `FiatCurrency`, `SpotPriceInputCurrency` is forced to that fiat currency and its unit price (`USD` or `EUR`) is set to `1m`.
  3. **Implied Disposal Price**: Else if `RequiresFromAsset` and `ToAssetId` is a `FiatCurrency`, `SpotPriceInputCurrency` is set to the counterparty fiat currency and unit price is `amountSpent > 0 ? amountReceived / amountSpent : 0m`.
  4. **Validation**: Throws `ArgumentException` if `SpotPriceInputCurrency` is null or both `SpotPriceUSD` and `SpotPriceEUR` are null.
- **Fee Price Resolution (`TransactionPriceResolver.ResolveFeePrice`)**:
  - If `FeeAssetId` is a `FiatCurrency`, parity (`1m`) is assigned automatically.
  - If all fee price fields (`feeAssetId`, `feeSpotPriceUSD`, `feeSpotPriceEUR`, `feePriceInputCurrency`) are null/empty, `FeePrice` is `null`.
- **Unified Creation & Update Path**: Both `Transaction.Create(...)` (plus typed factory methods `CreateSwap`, `CreateDeposit`, `CreateWithdrawal`, `CreateReward`, `CreateLoss`) and `Transaction.Update(...)` delegate to `SetCoreDetails(...)`, guaranteeing identical invariant enforcement on create and edit. (`Update` preserves `UsdEurExchangeRate` and `BrokerTransactionId`.)

### Wizard & Ledger Rules (`TransactionFormComponent` & `TransactionsComponent`)
- **3-Step Linear Wizard (`MatStepper`)**:
  1. **Core Details**: Type grouped into `Transfers` (`DEPOSIT`, `WITHDRAWAL`) and `Taxable Events` (`SWAP`, `REWARD`, `LOSS`); Date (`maxDate = today`) + Time (`HH:mm:ss`); conditional From/To selectors. `Deposit`/`Withdrawal` auto-lock the fiat leg to `taxCurrency` (`EUR`).
  2. **Pricing & Fees**: Shown when `requiresSpotPrice` and neither leg is fiat. Transitioning Step 1 → Step 2 calls `GET /api/Asset/{id}/price` to suggest a spot price (rounded to 2 decimals). If user input deviates by `> 3%` (`spotPriceDeviation() > 0.03`), user must check `"Proceed with this valuation"` (`spotPriceDeviationConfirmed`). When `feeAsset` equals the primary priced asset, fee pricing links directly to Spot Price; otherwise separate fee valuation is required for non-fiat fees. Fee amount and fee asset must either both be provided or both be omitted.
  3. **Review**: Summary grid, unit/total fiat valuation, fee valuation, optional `Notes`, HTTP error display (`parseHttpError`), and submit.
- **Interactive Unit/Total Input (`InteractivePriceInputComponent`)**: Normalizes `,` to `.` and toggles between `UNIT` (price per asset) and `TOTAL` (total value ÷ `assetAmount`), emitting the derived unit price.
- **Post-Save Highlight & Async Spot Price Polling**: After saving/editing, navigates to `/transactions` with `state.updatedTransactionId`, scrolls to `#tx-{id}`, applies `.highlight-glow` for 2.5s, and polls `GET /api/Transaction/{id}/processed` up to 3 times at 1.5s intervals (`timer(1500, 1500)`) for rows missing `spotPrice` in `baseCurrency` while background FX sync completes.
- **Ledger Sorting**: Client-side sorting defaults to `date` descending; supports `date`, `type`, `from`, `to`, `spotPrice`, `fee`, and `profitLoss` via click or keyboard (`Enter`/`Space`) with `aria-sort`.

## 3. End-to-End Flow

```mermaid
sequenceDiagram
    participant UI as TransactionFormComponent
    participant API as TransactionController
    participant Handler as Add/UpdateTransactionHandler
    participant Queue as BackgroundTaskQueue
    participant Worker as QueuedHostedService

    UI->>API: POST /api/Transaction (or PUT /api/Transaction/{id})
    API->>Handler: Send(Add/UpdateTransactionCommand)
    Handler->>Handler: TransactionPriceResolver + ValidateInvariants
    Handler->>Handler: Save via IUnitOfWork
    Handler->>Queue: Enqueue SyncTransactionExchangeRateCommand(tx.Id)
    Handler-->>API: TransactionDto (200 OK)
    API-->>UI: Navigate to /transactions & highlight row
    Worker->>Queue: Dequeue SyncTransactionExchangeRateCommand
    Worker->>Worker: Fetch USD/EUR rate & update Transaction
```

## 4. Technical Touchpoints

### Backend
- **Controllers / Endpoints** (`src/Portfolio.API/Controllers/TransactionController.cs`):
  - `GET /api/Transaction` → `GetTransactionsQuery`
  - `GET /api/Transaction/{id}` → `GetTransactionByIdQuery`
  - `GET /api/Transaction/processed?currency={string?}` → `GetProcessedTransactionsQuery`
  - `GET /api/Transaction/{id}/processed` → `GetProcessedTransactionByIdQuery`
  - `GET /api/Transaction/types` → `GetTransactionTypesQuery`
  - `POST /api/Transaction` → `AddTransactionCommand`
  - `PUT /api/Transaction/{id}` → `UpdateTransactionCommand`
  - `DELETE /api/Transaction/{id}` → `DeleteTransactionCommand` (`204 NoContent`)
- **Domain**: `Transaction`, `TransactionType`, `TransactionPriceResolver`, `Price`
- **Persistence**: `TransactionConfiguration` (table `"Transaction"`, `decimal(36, 18)` quantities/prices, `ComplexProperty` `SpotPrice`, optional `OwnsOne` `FeePrice`, `DeleteBehavior.Restrict` FKs on `FromAssetId`, `ToAssetId`, `FeeAssetId`), `TransactionRepository` (eagerly includes `FromAsset`, `ToAsset`, `FeeAsset`).

### Frontend
- **Routes**: `/transactions` (`TransactionsComponent`), `/new-transaction` and `/edit-transaction/:id` (`TransactionFormComponent`)
- **Services**: `PortfolioService` (normalizes .NET decimal strings to `number` and appends `'Z'` to naive UTC date strings)
- **Shared Components**: `AssetSelectorComponent`, `AssetSearchDialogComponent`, `InteractivePriceInputComponent`, `ConfirmDialogComponent`, `WashSaleDetailsDialogComponent`, `AssetChipComponent`

## 5. Configuration, Errors & Known Gaps

- **Error Handling**:
  - `ArgumentExceptionHandler` maps domain/application `ArgumentException`s to `400 Bad Request` `{ "message": "..." }`.
  - Missing transaction on `GET` returns `404 NotFound`; `DeleteTransactionCommandHandler` logs a warning and returns silently if not found; `UpdateTransactionCommandHandler` throws `KeyNotFoundException` if not found (unhandled by `ArgumentExceptionHandler`, resulting in `500`/ProblemDetails).
- **Known Limitations / Technical Debt**:
  - **ConfirmDialog Bug**: In `ConfirmDialogComponent` (`src/Portfolio.Client/src/app/shared/components/confirm-dialog/confirm-dialog.component.ts`), both the Confirm and Cancel buttons currently bind `[mat-dialog-close]="true"`, meaning cancelling the delete confirmation dialog also evaluates as truthy.
  - **No Negative-Amount Guard in Domain**: `Transaction.ValidateInvariants` validates dates, asset legs, and fiat transfer currency, but relies on UI/caller validation for negative `AmountSpent`, `AmountReceived`, or `Fee`.
  - **No Pagination or Filtering**: `TransactionsComponent` fetches and renders all processed transactions without search/filter controls or pagination.
