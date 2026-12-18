# Architecture Decision Records (ADRs)

ADRs capture *why* significant architectural, domain, infrastructure, or frontend decisions were made in **Clarity Console**, along with alternatives considered, trade-offs, and conditions for revisiting them.

## Decision Log

| ID | Title | Status | Date | Summary |
| :--- | :--- | :--- | :--- | :--- |
| [ADR-0001](./ADR-0001-clean-architecture-and-cqrs.md) | Clean Architecture, DDD & MediatR CQRS | `Accepted` | 2026-12-13 | Four-layer .NET 10 dependency flow with thin controllers and MediatR command/query handlers |
| [ADR-0002](./ADR-0002-smart-enums-for-domain-models.md) | Ardalis.SmartEnum for Rich Domain Types | `Accepted` | 2026-12-13 | Behavioral enums (`TransactionType`, `AssetType`, `FiatCurrency`) persisted as strings and serialized cleanly |
| [ADR-0003](./ADR-0003-dual-currency-price-and-async-fx.md) | Dual-Currency `Price` Value Object & Async FX Sync | `Accepted` | 2026-12-13 | Store `USD` and `EUR` prices with `InputCurrency`, derive missing side asynchronously via `BackgroundTaskQueue`, and split Tax (`EUR`) vs. Display (`USD`) currencies |
| [ADR-0004](./ADR-0004-fifo-and-wash-sale-flagging.md) | FIFO Cost Basis & Non-Mutating Wash-Sale Flagging | `Accepted` | 2026-12-13 | Chronological FIFO queue per asset and 2-month forward `Swap` wash-sale flagging without mutating cost basis |
| [ADR-0005](./ADR-0005-multi-provider-market-data-and-caching.md) | Keyed Multi-Provider Market Data & Selective Caching | `Accepted` | 2026-12-13 | Route Crypto to CoinGecko, Stocks/ETFs to Twelve Data, and Fiat FX to Frankfurter behind keyed DI and `IMemoryCache` decorators |
| [ADR-0006](./ADR-0006-angular-signals-and-clarity-design-system.md) | Angular 21 Signals, Signal Forms & Midnight Crimson Design System | `Accepted` | 2026-12-13 | Standalone components with Signals, experimental Signal Forms, `IntlDatePipe`, and flat terminal-dark Material 3 tokens |

> [!NOTE]
> Dates (`2026-12-18`) reflect when these historical architectural decisions were formally codified into the ADR log based on existing repository history and code.

## ADR Lifecycle & Rules

- **Statuses**: `Proposed` → `Accepted` → `Deprecated` or `Superseded by ADR-YYYY`.
- **Immutability**: Once `Accepted`, do not silently rewrite history to say the opposite. Create a new ADR that supersedes the old one and update the old ADR's status header.
- **Template**: Use [`../templates/ADR_TEMPLATE.md`](../templates/ADR_TEMPLATE.md) and sequential 4-digit IDs (`ADR-0007-...`).
