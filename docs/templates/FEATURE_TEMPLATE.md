# Feature Specification Template

Use this template when documenting a new or updated capability under `docs/features/`. Keep descriptions grounded in implemented behavior and update the document whenever business rules, endpoints, or UI flows change.

---

# Feature: <Feature Name>

- **Status**: `Active` | `Partial` | `In Planning` | `Deprecated`
- **Owner / Area**: `<Backend | Frontend | Full-Stack>`
- **Last Verified**: `YYYY-MM-DD`
- **Related ADRs**: [ADR-XXXX](../adr/ADR-XXXX-short-title.md)

## 1. Purpose & User Value

Brief summary of what problem this feature solves, who uses it, and what success looks like.

## 2. Business Rules & Domain Invariants

Explicit list of rules, formulas, thresholds, edge cases, and validation constraints.

- **Rule 1**: ...
- **Edge Case / Limitation**: ...

## 3. End-to-End Flow

Step-by-step sequence (user action → frontend → API → application handler → domain/infrastructure → persistence/UI update). Use a Mermaid sequence or flowchart diagram when helpful.

```mermaid
sequenceDiagram
    participant UI as Angular Client
    participant API as ASP.NET API
    participant App as Application / Domain
    UI->>API: HTTP Request
    API->>App: Command / Query
    App-->>API: Result DTO
    API-->>UI: Response
```

## 4. Technical Touchpoints

### Backend
- **Controllers / Endpoints**: `METHOD /api/...` (`ControllerName`)
- **CQRS Commands / Queries**: `CommandOrQueryName` → `HandlerName`
- **Domain Entities / Services**: `Entity`, `DomainService`
- **Infrastructure / Persistence / External APIs**: `Repository`, `Provider`, cache TTLs, background jobs

### Frontend
- **Routes**: `/route-path` (`ComponentName`)
- **Services & State**: `ServiceName`, Signals / RxJS streams
- **Key Components**: `SharedComponent`

## 5. Configuration, Errors & Known Gaps

- **Configuration / Secrets**: Required `appsettings` / user-secrets / environment keys
- **Error Handling**: Expected HTTP status codes, domain exceptions, fallback behaviors
- **Known Limitations / Technical Debt**: Documented gaps or intentional constraints so they are not forgotten
