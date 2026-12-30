# Design unified UML Model, Package ownership, focused Diagram Views, and cross-diagram links

## Description

Today `TimeWarp.Ramani` provides five independent diagram builders (`ClassModel.Named`, `Machine.Named`, `Interaction.Named`, `UseCaseModel.Named`, `PackageModel.Named`), and `timewarp-dev-tools-app` (`/model-explorer`) discovers them only by scanning `.cs` files and grouping them by folder path.

Live review of our first real Model-First proving ground (`timewarp-financial` task 016 — 9 models: `Financial slices`, `Financial capabilities`, `Financial books`, 3 state machines, 3 interactions) surfaced three structural limitations of fragment-only modeling:

1. **No separation between a semantic Model and Diagram Views:** Because `ClassModel.Named(...)` is both the type definition and one diagram, `timewarp-financial` had to put all 14 classes and 9 enumerations into a single 23-box `Financial books` diagram — unreadable at fit zoom (especially on smaller screens / mobile) — with no way to project focused 4–6 class views (*Ledger Core*, *Posting Rules*, *Reconciliation*) over shared types.
2. **No UML Package ownership or multi-file composition:** Classes, StateMachines, and Interactions are not semantically owned by declared Packages (`Ledger`, `ReaEvents`, `Reconciliation`, …). In `Model Explorer`, grouping comes from folder names rather than UML Package ownership, and cross-package associations are not checked against the declared `PackageModel` dependency graph.
3. **Weak cross-diagram traceability:** Apart from `Package.BoundTo(namespace)` and optional `Interaction.BoundTo(ClassModelDefinition)`, links between `UseCase` ↔ `Interaction`, `Class` ↔ `StateMachine`, and `Interaction` lifelines ↔ `Package`/`Class` are unverified, forcing Model Explorer's `Cross-references` panel to rely on name-matching heuristics.

Run a `tw-rfc-ballot` RFC (`rfc/rfc.md`) with independent multi-model ballots to lock down the design for a lightweight, C#-native **Unified Model + Package Ownership + Focused Diagram Views + Cross-Diagram Links** layer in `TimeWarp.Ramani` (and its read/projection contract for `TimeWarp.Ramani.Roslyn` / `TimeWarp.Ramani.DevTools` / `timewarp-dev-tools-app`), using `timewarp-financial` as the concrete example.

## Decisions to ballot in `rfc/rfc.md`

1. **Decision 1 — Model vs Diagram View separation:** How a root UML Model owns Packages, Classes, Enumerations, StateMachines, UseCases, and Interactions once, while named Diagram Views project focused subsets (e.g., 4–6 classes per view, optional hide/group enumerations, cross-package view subsets) without duplicating definitions.
2. **Decision 2 — Multi-file composition across vertical slices (`TWA0009`):** How a single Model is composed across slice-owned `.cs` files (e.g., `features/ledger/`, `features/rea-events/`, `features/reconciliation/`) without forcing a monolithic model file or breaking `TWA0009` slice isolation — including how both runtime C# compilation and static `TimeWarp.Ramani.Roslyn` analysis resolve the composed Model.
3. **Decision 3 — Package ownership & dependency validation:** How Packages own their Classes, StateMachines, and Interactions, and how cross-package associations/references validate automatically against the declared `PackageModel` dependency edges (complementing Muundo `.slnx` conformance).
4. **Decision 4 — Typed cross-diagram semantic links:** Which cross-diagram links become first-class typed/validated DSL bindings (`Class ↔ StateMachine`, `UseCase ↔ realizing Interaction / Package`, `Interaction lifeline ↔ Package / Class` and operation/signal validation) versus staying lightweight references.
5. **Decision 5 — Roslyn / DevTools / Model Explorer contract & backward compatibility:** How `TimeWarp.Ramani.Roslyn` and `TimeWarp.Ramani.DevTools` expose the unified `Model → Package → Elements + Views` hierarchy (and real cross-references) to `timewarp-dev-tools-app` while keeping existing standalone fragments (`ClassModel.Named`, `Machine.Named`, etc.) working with zero breaking churn.

## Scope & Out of Scope

- **In scope:** Produce `rfc/rfc.md` following `tw-rfc-ballot` (problem statement, evidence matrix grounded in `timewarp-ramani`, `timewarp-dev-tools-app`, and `timewarp-financial` task 016, concrete C# DSL sketches for `timewarp-financial`, numbered decisions with options/trade-offs/author leans, independent multi-reviewer ballots including an adversarial pass, and tally). Fold resolved decisions into an authoritative design spec / ADR under `documentation/` (and, if unanimous, proposed implementation child tasks via `ganda kanban reserve --parent 091 --title ...` with `Lands-with: 091`).
- **Out of scope for this RFC pass:** Do **not** implement the new runtime, Roslyn, or DevTools C# packages in this pass — keep this pass focused on locking the DSL and contract cleanly for maintainer sign-off before coding begins.

## Checklist

- [x] Inventory current `timewarp-ramani` builders (`Classes`, `StateMachine`, `Interactions`, `UseCases`, `Packages`, `Roslyn`, `DevTools`) and `timewarp-dev-tools-app` `ModelIndex`/`ModelWorkspace` as the evidence matrix
- [x] Draft `rfc/rfc.md` with concrete `timewarp-financial` C# DSL sketches and the 5 numbered decisions (options, trade-offs, author leans)
- [x] Collect independent multi-model reviewer ballots (including an adversarial review) under `## Reviewer opinions` in `rfc/rfc.md`
- [x] Re-verify falsifiable claims against the codebase and complete the tally table in `rfc/rfc.md`
- [ ] Fold unanimous decisions into an authoritative design spec under `documentation/` (or pause for maintainer resolution on any dissent) and outline the ordered implementation breakdown (`timewarp-ramani` → `timewarp-dev-tools-app` → `timewarp-financial`)

## Session

- Created: 3806 (2026-12-30)

## Notes

- Proving ground: `timewarp-financial` task 016 (`source/container-apps/web/financial-models/`) currently parked on PR #60 waiting for this design decision.
- Secondary consumer ergonomics: focused 4–6 element Diagram Views must be readable on small/mobile screens as well as desktop Model Explorer, and keep C# DSL authoring compact for both humans and coding agents (high compression, low boilerplate).

## Resume note

Maintainer (Steven, 2026-12-30) resolved both dissents in `rfc/rfc.md`: Decision 3 = structural edges only (lifelines are collaboration/navigation links, not `Depends` edges) plus model-level shared enumerations (`Currency`, `Side`); Decision 4 = staged validation (error in `CheckLinkedMachines` and complete compilations, non-fatal warning on partial/single-file Roslyn reads). Keep all verified ballot constraints (`Compose` instead of `Include`, etc.), fold the approved design spec into `documentation/`, update `rfc/rfc.md` banner to folded/resolved, and mint the ordered `timewarp-ramani` implementation child tasks via `ganda kanban reserve --parent 091 --title ...` (`Lands-with: 091`). Do not implement the new packages in this PR.
