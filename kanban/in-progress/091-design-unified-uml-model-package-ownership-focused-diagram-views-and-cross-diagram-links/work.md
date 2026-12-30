# Work

## Goal (implementer restatement)

Design a lightweight C#-native unified Model, Package ownership, focused Diagram Views, and cross-diagram links layer for TimeWarp.Ramani, plus the read and projection contract for TimeWarp.Ramani.Roslyn, TimeWarp.Ramani.DevTools, and timewarp-dev-tools-app, using timewarp-financial as the concrete example. This pass locks the DSL and the contract. It does not implement the runtime, Roslyn, or DevTools packages.

- Inventory current timewarp-ramani builders (Classes, StateMachine, Interactions, UseCases, Packages, Roslyn, DevTools) and timewarp-dev-tools-app ModelIndex and ModelWorkspace as the evidence matrix.
- Draft rfc/rfc.md with concrete timewarp-financial C# DSL sketches and the 5 numbered decisions (options, trade-offs, author leans).
- Collect independent multi-model reviewer ballots (including an adversarial review) under ## Reviewer opinions in rfc/rfc.md.
- Re-verify falsifiable claims against the codebase and complete the tally table in rfc/rfc.md.
- Fold unanimous decisions into an authoritative design spec under documentation/ (or pause for maintainer resolution on any dissent) and outline the ordered implementation breakdown (timewarp-ramani, then timewarp-dev-tools-app, then timewarp-financial).

## Session

- RFC oracle: Grok, ganda task-work body tw-rfc-ballot (2026-12-30)
- Ballot: Claude Opus 5.6, `claude -p`, 2026-12-30
- Ballot: Codex adversarial, model gpt-6.3-astra, session `01a2c5b7-3511-7f12-a389-6338f6ed556d`, 2026-12-30
- Ballot: Grok reviewer subagent, 2026-12-30
- Fold-in: Grok, ganda task-work body tw-rfc-ballot, after Steven's resolution (2026-12-30)
- Review round 1 (2026-12-30) — Codex, general, effort 3, with a read-only source check by gpt-6-luna.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2026-12-30T07:26:25Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4

## Notes

- `rfc/rfc.md` holds the evidence, the five decisions, the three ballots, the re-verification, and the tally. Its banner now points at the folded spec.
- Decisions 1, 2, and 5 were 3–0 for option A. Steven resolved Decision 3 (structural edges only, plus model-level `Currency` and `Side`) and Decision 4 (staged machine validation) on 2026-12-30.
- The folded contract is `documentation/unified-model.md`. The composition method is `Compose`. The Roslyn type is `UnifiedModelReading`.
- Implementation children, in order, with `Lands-with: 091`: `091-001` allow-set, `091-002` runtime package, `091-003` Roslyn reader, `091-004` DevTools per-view diagrams. `Depends on` is written in those kitchens. `ganda kanban depend` was not run, because that command lands the kitchen on the default branch.
- Downstream work stays in the other repos. `timewarp-dev-tools-app` (after this task merges, and after that repo's task 063 for a project compilation) and `timewarp-financial` (after the package ships) are named in the spec and are not reserved here.
- Deferred on purpose: `Records(On)` and the class generator reading `Model` chains, object-model views, a box-count diagnostic, and a Blazor component for `ModelDefinition`.
- The 2026-12-30 block (open dissents on Decisions 3 and 4) is cleared by the resume note. This walk folds the resolution.

## Results

Steven resolved the two dissents, and this walk folded the ballot into `documentation/unified-model.md`. Decisions 1, 2, and 5 stay option A (`Model` plus views, `Compose` across slice namespaces, an additive `UnifiedModelReading` with one render per view). Decision 3 validates structural edges only and allows model-level shared enumerations. Decision 4 errors in `CheckLinkedMachines` and on a complete Roslyn read, and warns when a partial read cannot see `Machine.Named`. Ordered children `091-001` through `091-004` carry the implementation and land with this task. The runtime, Roslyn, and DevTools packages are not implemented here. An earlier audit on this branch set the package version in `source/Directory.Build.props` to `1.0.0-beta.40`.

### Review disposition

Round 1 (general, effort 3) requests a fix pass. Three bugs remain open (M1–M3) and one nit remains open (M4). The reader return type, workspace discovery, worked example, and ballot path need correction. No findings are fixed or waived. See [framework](review/review-framework.md) and the host-generated [round 1 review](review/round-1/merged.md) and [verdict](review/round-1/verdict.json). The review used the recorded gates and did not rerun them.

### How to validate

**Smoke**

Open `documentation/unified-model.md` and the tally in `kanban/to-do/091-design-unified-uml-model-package-ownership-focused-diagram-views-and-cross-diagram-links/rfc/rfc.md`.

**Expect**

The tally status column says folded. The spec uses `Compose`, model-level `Currency` and `Side`, lifelines that are not `Depends` edges, and `MachineLinkResolution.Required` for a complete read. Checklist item 5 in `task.md` is ticked. Kitchens `091-001`, `091-002`, `091-003`, and `091-004` each contain `Lands-with: 091`. `091-002` depends on `091-001`, `091-003` on `091-002`, and `091-004` on `091-003`.

**Automated**

`./bin/dev build` — exit 0, 0 warnings, 0 errors (2026-12-30).
`ganda repo audit --fix` — exit 0, 50 passed, 0 failed, 3 advisory warnings (`build-code-style`, `build-settings`, `gitignore-scope`). Those three are the existing MSBuild and readme advisories. No test file was added or edited, and no production C# changed, so no test file was run.

**Not in scope:** implementing `TimeWarp.Ramani.Model`, the Roslyn reader, or the DevTools reader.

## Spec corrections

- The brief says five diagram builders. `RamaniModelKind` has six values. `ObjectModel` is the sixth and stays out of this design. The five named in the brief are the ones the decisions cover.
- The brief's example paths `features/ledger/`, `features/rea-events/`, and `features/reconciliation/` are not on the task 016 tree. The package model binds those names as namespaces. The nine chains live in `financial-models/`.
- "Include edges only" on the use-case model was wrong. The file has 26 `Associate` edges and 6 `Include` edges. Corrected in the RFC evidence row.
