# Feature Specifications

Detailed documentation of implemented features, business rules, domain formulas, API contracts, and Angular UI flows.

## Feature Catalog

| Feature | Status | Summary | Spec |
| :--- | :--- | :--- | :--- |
| **Portfolio Dashboard & Metrics** | `Active` | Real-time portfolio valuation, P&L metrics, net deposits, cost basis, and holdings allocation table | [portfolio-dashboard.md](./portfolio-dashboard.md) |
| **Transactions & Ledger** | `Active` | Manual transaction lifecycle, multi-step wizard, interactive unit/total price entry, validation invariants, and ledger sorting | [transactions-and-ledger.md](./transactions-and-ledger.md) |
| **Tax Reporting & Wash Sales** | `Active` | FIFO inventory engine, EUR tax-currency P&L, 2-month wash-sale detection, and annual tax report UI | [tax-reporting-and-wash-sales.md](./tax-reporting-and-wash-sales.md) |
| **Multi-Currency & FX Sync** | `Active` | Dual-currency `Price` value object, EUR tax vs. USD display split, Frankfurter integration, and async FX enrichment | [multi-currency-and-fx-sync.md](./multi-currency-and-fx-sync.md) |
| **Asset Catalog & Market Data** | `Active` | Multi-provider search (CoinGecko & Twelve Data), caching TTLs, asset syncing, logos, and catalog refresh jobs | [asset-catalog-and-market-data.md](./asset-catalog-and-market-data.md) |
| **Frontend Shell & DevOps** | `Active` | Angular 21 app shell, Midnight Crimson design system, date/error utilities, Docker, and GitHub Actions CI/CD to IIS | [frontend-shell-and-devops.md](./frontend-shell-and-devops.md) |
| **Transaction Import** | `In Planning` | *Currently in active planning — intentionally excluded from documentation generation until planning concludes. Do not modify or document without explicit instruction.* | — |

## Adding or Updating a Feature Spec

1. Copy [`../templates/FEATURE_TEMPLATE.md`](../templates/FEATURE_TEMPLATE.md) into `docs/features/<feature-slug>.md`.
2. Fill every section using verified code behavior (exact endpoints, formulas, edge cases, and known gaps).
3. Register the new entry in the catalog table above and link relevant ADRs.
