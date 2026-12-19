# Clarity Console - Project & Documentation Guidelines

These repository-wide rules apply to all agents working in `clarity-console`.

## 1. Documentation System (Source of Truth)

All living system knowledge lives under [`docs/`](./docs/README.md):

- **Hub & Navigation**: [`docs/README.md`](./docs/README.md)
- **Architecture Overview**: [`ARCHITECTURE.md`](./ARCHITECTURE.md)
- **Feature Specifications**: [`docs/features/`](./docs/features/README.md) - exact business rules, domain formulas, API endpoints, UI flows, configuration, and known gaps.
- **Architecture Decision Records (ADRs)**: [`docs/adr/`](./docs/adr/README.md) - why structural, domain, persistence, caching, or UI decisions were made, plus alternatives and guardrails.
- **Templates**: [`docs/templates/FEATURE_TEMPLATE.md`](./docs/templates/FEATURE_TEMPLATE.md) and [`docs/templates/ADR_TEMPLATE.md`](./docs/templates/ADR_TEMPLATE.md).
- **Product & UI Design Context**: [`.agents/context/PRODUCT.md`](./.agents/context/PRODUCT.md) and [`.agents/context/DESIGN.md`](./.agents/context/DESIGN.md).
- **Commit Convention**: [`docs/COMMIT_CONVENTION.md`](./docs/COMMIT_CONVENTION.md).

## 2. Mandatory Documentation Maintenance Rules

1. **Keep Feature Specs Synced With Code**:
   - Whenever you implement, modify, or fix a feature's business rules, calculations, endpoints, DTOs, caching, background jobs, or UI flows, update the matching file in `docs/features/` (or create a new spec from `docs/templates/FEATURE_TEMPLATE.md` and register it in `docs/features/README.md`) in the same task.
   - Update the `Last Verified` date and `Known Limitations / Technical Debt` if you resolve or uncover a gap.
2. **Record Architectural & Domain Decisions in ADRs**:
   - Whenever you introduce a new pattern, dependency, persistence mapping, external provider, tax/calculation rule, or cross-cutting trade-off, create a new sequentially numbered ADR (`docs/adr/ADR-XXXX-short-title.md`) using `docs/templates/ADR_TEMPLATE.md` and register it in `docs/adr/README.md`.
   - Never silently rewrite an `Accepted` ADR to reverse its conclusion; create a new ADR and mark the previous one `Superseded by ADR-YYYY`.
3. **Document Verified Reality Only**:
   - Base all documentation strictly on code and configuration you directly read in the repository. Never document planned or unimplemented behavior as active.
4. **Respect `In Planning` Boundaries**:
   - Before touching or documenting a feature, check its status in [`docs/features/README.md`](./docs/features/README.md).
   - Features marked `In Planning` (such as **Transaction Import**) must **not** be refactored, extended, or prematurely documented unless the user explicitly asks to work on them.

## 3. Repository Conventions

- **Architecture Guardrails**: Keep `Portfolio.Domain` free of infrastructure/framework dependencies; delegate all API controller reads and writes through MediatR (`CancellationToken` passed through); preserve `Price` / `SmartEnum` invariants.
- **UI Design Guardrails**: Follow `.agents/context/DESIGN.md` (Midnight Crimson palette, Flat-By-Default, `#FF0054` ≤10%, semantic gain `#FAFF70` / loss `#9B8EFD` / error `#D62828`, UTC date normalization via `PortfolioService` + `IntlDatePipe`).
- **Commits**: Always follow [`docs/COMMIT_CONVENTION.md`](./docs/COMMIT_CONVENTION.md) (types, layer scopes, imperative lowercase subject ≤ 72 chars, straight single quotes in bullets).
- **Documentation Workflow Skill**: Activate `.agents/skills/document-change/SKILL.md` when creating or updating feature specs and ADRs.
