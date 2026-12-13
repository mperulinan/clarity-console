# Clarity Console Documentation Hub

Central knowledge base for **Clarity Console**. Capturing how implemented features work, why architectural decisions were made, and which conventions govern changes.

## Quick Navigation

| Area | Location | Purpose |
| :--- | :--- | :--- |
| **System Architecture** | [`ARCHITECTURE.md`](../ARCHITECTURE.md) | High-level layer topology, dependency rules, and core system design |
| **Feature Specifications** | [`docs/features/`](./features/README.md) | Detailed functional specs, business rules, formulas, APIs, and UI flows |
| **Architecture Decision Records** | [`docs/adr/`](./adr/README.md) | Historical log of key technical & domain decisions, trade-offs, and guardrails |
| **Design & Product Context** | [`.agents/context/`](../.agents/context/PRODUCT.md) | Brand personality, Midnight Crimson design tokens, and UX principles |
| **Commit Convention** | [`COMMIT_CONVENTION.md`](./COMMIT_CONVENTION.md) | Conventional Commits specification, scopes, and formatting rules |
| **Templates** | [`docs/templates/`](./templates/) | Reusable templates for new [features](./templates/FEATURE_TEMPLATE.md) and [ADRs](./templates/ADR_TEMPLATE.md) |

## How Documentation Is Maintained

1. **Feature changes** → Update the corresponding spec in [`docs/features/`](./features/README.md) (or add a new one from [`FEATURE_TEMPLATE.md`](./templates/FEATURE_TEMPLATE.md)) alongside the code change.
2. **Architectural or domain-rule decisions** → Create a new numbered record in [`docs/adr/`](./adr/README.md) from [`ADR_TEMPLATE.md`](./templates/ADR_TEMPLATE.md). Never overwrite past accepted ADRs silently; supersede them with a new ADR when reversing a decision.
3. **Verify against code** → Feature specs and ADRs must reflect actual implemented behavior (file paths, symbols, formulas, cache TTLs, endpoints) rather than unimplemented wishes.
4. **Respect active planning** → Features marked `In Planning` in [`docs/features/README.md`](./features/README.md) must not be altered or prematurely finalized until planning finishes.
