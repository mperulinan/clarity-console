# Feature: Frontend Shell, Design System & DevOps

- **Status**: `Active`
- **Owner / Area**: `Frontend & Infrastructure`
- **Last Verified**: `2026-12-13`
- **Related ADRs**: [ADR-0006](../adr/ADR-0006-angular-signals-and-clarity-design-system.md)

## 1. Purpose & User Value

Provides the Angular 21 single-page application shell, consistent Midnight Crimson visual language, timezone-safe date and error utilities, containerization via Docker Compose, and automated CI/CD verification and deployment to Windows IIS.

## 2. Business Rules & Domain Invariants

### Routing & App Shell (`app.routes.ts`, `app.config.ts`, `app.ts`)
- **Routes**:
  - `''` → `DashboardComponent` (`Dashboard • Clarity Console`)
  - `'transactions'` → `TransactionsComponent` (`Transactions • Clarity Console`)
  - `'tax-report'` → `TaxReportComponent` (`Tax Report • Clarity Console`)
  - `'new-transaction'` → `TransactionFormComponent` (`New Transaction • Clarity Console`)
  - `'edit-transaction/:id'` → `TransactionFormComponent` (`Edit Transaction • Clarity Console`)
  - `'import'` → `ImportComponent` (`Import CSV • Clarity Console`) *(accessed from `TransactionsComponent`, not listed in sidebar `navItems`)*
  - `'**'` → redirects to `''`
- **Collapsible Sidebar**: Starts collapsed (`sidebarExpanded = signal(false)`, `64px` wide; `220px` expanded). Below `768px` viewport width, collapses to `0px` with a floating toggle button and overlay drawer. Grouped into `portfolio` (`Dashboard`, `Transactions`), `tax` (`Tax Report`), and bottom CTA (`New Transaction`).
- **Bootstrap Providers (`app.config.ts`)**: `provideBrowserGlobalErrorListeners()`, `provideRouter(routes)`, `provideHttpClient(withFetch())` (no HTTP interceptors), `provideNativeDateAdapter()`, `provideAppInitializer(() => inject(CurrencyService).initialize())`, and `LOCALE_ID` bound to `navigator.language`.

### Design System ("The Clarity Console" — `styles.scss`, `m3-theme.scss`, `.agents/context/DESIGN.md`)
- **Flat-By-Default & Midnight Crimson Palette**:
  - `--color-bg-base: #171216`, `--color-bg-surface: #221C20`, `--color-primary: #FF0054` (used ≤10% of surface), `--color-text: #E8ECF4`, `--color-text-muted: #8B93A8`.
  - Semantic tokens: `--color-gain: #FAFF70` (Gold), `--color-loss: #9B8EFD` (Purple), `--color-error: #D62828` (Deep Red), `--color-warning: #F59E0B` (Amber).
  - Typography: `Manrope` for UI/display prose, `Work Sans` (`tabular-nums`) for numeric/financial data.

### Shared Client Utilities
- **`IntlDatePipe` (`shared/pipes/intl-date.pipe.ts`)**: Formats dates with `Intl.DateTimeFormat` using injected `LOCALE_ID`, supporting `includeTime: boolean | 'seconds'` or custom `IntlDateTimeFormatOptions`. Paired with `PortfolioService` normalization that appends `'Z'` to naive UTC timestamps from .NET.
- **`parseHttpError` (`shared/utils/http-error-message.ts`)**: Categorizes `HttpErrorResponse` (`status === 0` → `'network'`, `4xx` → `'validation'`, `5xx` → `'server'`, else `'unknown'`) and extracts messages from `error.errors`, `message`, `detail`, `title`, or string bodies.

### CI/CD Pipeline (`.github/workflows/ci-cd.yml`)
- **Triggers**: `push` and `pull_request` on `main`.
- **`build-and-test-api` (`ubuntu-latest`, .NET `10.0.x`)**: `dotnet restore` → `dotnet build` → `dotnet test` with XPlat Code Coverage → `CodeCoverageSummary` enforcing thresholds `60 80` (`fail_below_min: true`) + PR coverage comment.
- **`build-and-test-client` (`ubuntu-latest`, Node.js `24.x`)**: `npm ci` → `npm run build` → `npm run test -- --watch=false --coverage`.
- **`deploy-to-iis` (`self-hosted` Windows runner, `push` to `main` only)**: Stops `PortfolioAPI` and `PortfolioClient` IIS AppPools, publishes .NET API (injecting `DB_CONNECTION_STRING`, `COINGECKO_API_KEY`, `TWELVEDATA_API_KEY` into `appsettings.json`) and Angular `dist/portfolio.client/browser` via `robocopy /MIR` to `C:\inetpub\wwwroot\portfolio-api` and `C:\inetpub\wwwroot\portfolio-client`, then restarts both AppPools.

### Local Containerization (`docker-compose.yml`)
- Project `portfolio`: `api` (`8080:8080`, `ASPNETCORE_ENVIRONMENT=Development`) and `client` (`80:80`, depends on `api`).

## 3. End-to-End Flow

```mermaid
flowchart LR
    PR["Push / PR to main"] --> APIJob["build-and-test-api (Ubuntu, .NET 10, >=60% cov)"]
    PR --> ClientJob["build-and-test-client (Ubuntu, Node 24, Vitest)"]
    APIJob --> Gate{"push to main?"}
    ClientJob --> Gate
    Gate -->|Yes| Deploy["deploy-to-iis (Self-hosted Windows, robocopy + AppPools)"]
```

## 4. Technical Touchpoints

- **Frontend Core**: `src/Portfolio.Client/src/app/app.ts`, `app.html`, `app.scss`, `app.routes.ts`, `app.config.ts`, `src/styles.scss`, `src/m3-theme.scss`
- **Shared Primitives**: `asset-avatar`, `asset-chip`, `badge`, `button`, `confirm-dialog`, `empty-state`, `skeleton`, `intl-date.pipe.ts`, `http-error-message.ts`, `transaction-icons.constants.ts`
- **API Hosting**: `src/Portfolio.API/Extensions/ServiceCollectionExtensions.cs` (CORS `_myAllowSpecificOrigins`, JSON `NumberHandling`, `SmartEnumValueConverter<TransactionType, string>`, Swagger), `WebApplicationExtensions.cs` (static files + SPA `MapFallbackToFile("/index.html")`)
- **Solution & Pipelines**: `Portfolio.slnx`, `docker-compose.yml`, `.github/workflows/ci-cd.yml`

## 5. Configuration, Errors & Known Gaps

- **API CORS**: Currently configured with `AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()` (`_myAllowSpecificOrigins`).
- **Known Limitations / Technical Debt**:
  - `Portfolio.API` also serves static SPA fallback (`UseDefaultFiles`, `UseStaticFiles`, `MapFallbackToFile("/index.html")`), while IIS deployment deploys `PortfolioAPI` and `PortfolioClient` as separate AppPools/sites.
  - No `HttpInterceptor` is registered in `app.config.ts`; individual components handle errors via `parseHttpError`.
