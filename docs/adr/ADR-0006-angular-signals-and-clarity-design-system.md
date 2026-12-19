# ADR-0006: Angular 21 Signals, Signal Forms & Midnight Crimson Design System

- **Status**: `Accepted`
- **Date**: `2026-12-18`
- **Related Features**: [Frontend Shell & DevOps](../features/frontend-shell-and-devops.md), [Portfolio Dashboard](../features/portfolio-dashboard.md), [Transactions & Ledger](../features/transactions-and-ledger.md)

## Context

The frontend needed fine-grained reactivity for multi-step financial calculations (unit/total toggling, spot-price deviation warnings, live sorting, and currency state), consistent UTC-to-local date rendering across browsers, and a cohesive visual identity suitable for low-ambient-light personal use and technical portfolio demos without generic SaaS templates.

## Decision

1. **Standalone Angular 21 + Signals + Signal Forms**:
   - All routes in `app.routes.ts` lazy-load standalone components.
   - UI and shared currency state (`CurrencyService` loaded via `provideAppInitializer`) use Angular `signal()` and `computed()` alongside RxJS (`forkJoin`, `debounceTime`, `timer`) for HTTP streams.
   - `TransactionFormComponent` uses Angular Signal Forms (`@angular/forms/signals`) with reactive step gates and custom validators.
2. **UTC Date & Decimal Normalization**:
   - `PortfolioService` normalizes .NET decimal strings to JS `number` and appends `'Z'` to naive UTC timestamp strings from the API.
   - `IntlDatePipe` formats dates via `Intl.DateTimeFormat` using `LOCALE_ID` (`navigator.language`).
3. **Midnight Crimson "Clarity Console" Design System**:
   - Defined in `.agents/context/DESIGN.md`, `.agents/context/PRODUCT.md`, `src/styles.scss`, and `src/m3-theme.scss` combining Tailwind CSS and Angular Material 3 dark tokens.
   - Enforces a flat-by-default surface hierarchy (`#171216` base, `#221C20` surface), restrained Hot Crimson primary (`#FF0054` ≤10% screen area), semantic Gold gain (`#FAFF70`) / Purple loss (`#9B8EFD`) / Deep Red error (`#D62828`), and `Manrope` + tabular `Work Sans` typography.

## Alternatives Considered

- **NgRx / global store**: Rejected as unnecessary boilerplate for a single-user portfolio app where Signals + service-level `shareReplay`/signals cover state cleanly.
- **Default Angular Material theme with drop shadows**: Rejected in favor of flat tonal layering and Midnight Crimson semantics to maintain clear visual distinction between financial losses (`#9B8EFD`) and system errors (`#D62828`).

## Consequences

### Positive
- Minimal boilerplate and granular change detection via Signals.
- Consistent design language documented for both humans and AI assistants via `.agents/context/DESIGN.md` and `DESIGN.json`.
- Timezone bugs from naive .NET `DateTime` strings are avoided centrally in `PortfolioService` + `IntlDatePipe`.

### Negative / Trade-offs
- `@angular/forms/signals` is a newer Angular paradigm and may require migration adjustments across major Angular releases.
- `PortfolioService` currently has no global `HttpInterceptor`, so HTTP error parsing (`parseHttpError`) is invoked per component.

### Guardrails & Reversal Conditions
- Follow `.agents/context/DESIGN.md` color, elevation, and typography rules on all UI additions (no drop shadows, no >10% `#FF0054` usage, keep gain/loss colors distinct from system error red).
- Always route API date strings through `PortfolioService` UTC normalization and render with `intlDate`.
