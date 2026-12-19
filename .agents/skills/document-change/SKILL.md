---
name: document-change
description: >-
  Use this skill whenever code changes affect business rules, endpoints, domain calculations, UI flows, or architectural decisions in Clarity Console, or when the user asks to document a feature or decision under docs/features/ or docs/adr/.
---

# Document Change Runbook

Maintain Clarity Console's living documentation in `docs/features/` and `docs/adr/` so functional details and architectural rationale are never lost.

## Prerequisites & Boundaries

1. Check [`docs/features/README.md`](../../../docs/features/README.md) before starting. Do **not** document or modify any feature marked `In Planning` unless explicitly requested by the user.
2. Only document behavior, symbols, formulas, endpoints, configuration keys, and limitations directly verified in source files.

## Steps

### 1. Decide What Documentation Needs Updating

- **Feature behavior, formulas, APIs, UI flows, config, or bug/gap changes** → Update or create a spec in `docs/features/`.
- **Structural, domain-model, persistence, caching, library, or cross-cutting trade-off decisions** → Create (or supersede) an ADR in `docs/adr/`.
- Both may apply to a single change.

### 2. Update or Create a Feature Spec (`docs/features/`)

1. Read [`docs/templates/FEATURE_TEMPLATE.md`](../../../docs/templates/FEATURE_TEMPLATE.md) when creating a new spec.
2. Inspect the relevant Domain, Application, Infrastructure, API, and Client files to verify exact names, routes, formulas, and error handling.
3. Update or create `docs/features/<feature-slug>.md`:
   - Set `Status` (`Active`, `Partial`, `In Planning`, `Deprecated`) and `Last Verified` (`YYYY-MM-DD`).
   - Cross-link related ADRs in `Related ADRs`.
   - Document concrete business rules, formulas, edge cases, Mermaid flow, technical touchpoints, and `Known Limitations / Technical Debt`.
4. Ensure the feature is registered and linked in [`docs/features/README.md`](../../../docs/features/README.md).

### 3. Create or Supersede an ADR (`docs/adr/`)

1. Check [`docs/adr/README.md`](../../../docs/adr/README.md) for the next sequential 4-digit ID (`ADR-XXXX`).
2. Read [`docs/templates/ADR_TEMPLATE.md`](../../../docs/templates/ADR_TEMPLATE.md).
3. Write `docs/adr/ADR-XXXX-<short-slug>.md` with `Context`, `Decision`, `Alternatives Considered`, `Consequences` (Positive, Negative / Trade-offs), and `Guardrails & Reversal Conditions`.
4. If reversing a prior ADR, keep the old ADR's decision intact and update its `Status` header to `Superseded by ADR-XXXX`.
5. Register the new ADR in [`docs/adr/README.md`](../../../docs/adr/README.md) and link it from related feature specs.

### 4. Verify Documentation Integrity

- Confirm all relative Markdown links resolve to existing files.
- Confirm `ARCHITECTURE.md` and `README.md` remain consistent if high-level architecture changed.
- Follow [`docs/COMMIT_CONVENTION.md`](../../../docs/COMMIT_CONVENTION.md) (`docs: ...` or `docs(<scope>): ...`) when committing.
