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
- Fix pass 2: Grok, implement-fix-2, review round 1 M1 M2 M3 M4 (2026-12-30)
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2c5d7-deab-7462-bcf1-60d57fea6283, max-turns 500, Done — 2026-12-30T07:35:01Z
- Review round 2 (2026-12-30) — Codex, general, effort 2, uncapped, with a read-only cross-check by gpt-6-luna.

## Review

- Round 1: Changes requested — open M1, M2, M3, M4
- Fix pass 2 corrected M1 (additive `ReadUnified`), M2 (workspace discovery evidence and the app-task handoff), M3 (the `ChartOfAccounts` collision is in the worked example, and `Ledger` is the unique match), and M4 (task 091 plus kitchen-relative `rfc/rfc.md`). Round 2 verified all four fixes.
- Round 2: Done
## Notes

- `rfc/rfc.md` holds the evidence, the five decisions, the three ballots, the re-verification, and the tally. Its banner now points at the folded spec.
- Decisions 1, 2, and 5 were 3–0 for option A. Steven resolved Decision 3 (structural edges only, plus model-level `Currency` and `Side`) and Decision 4 (staged machine validation) on 2026-12-30.
- The folded contract is `documentation/unified-model.md`. The composition method is `Compose`. The Roslyn type is `UnifiedModelReading`.
- Implementation children, in order, with `Lands-with: 091`: `091-001` allow-set, `091-002` runtime package, `091-003` Roslyn reader, `091-004` DevTools per-view diagrams. `Depends on` is written in those kitchens. `ganda kanban depend` was not run, because that command lands the kitchen on the default branch.
- Downstream work stays in the other repos. `timewarp-dev-tools-app` (after this task merges, and after that repo's task 063 for a project compilation) and `timewarp-financial` (after the package ships) are named in the spec and are not reserved here.
- Deferred on purpose: `Records(On)` and the class generator reading `Model` chains, object-model views, a box-count diagnostic, and a Blazor component for `ModelDefinition`.
- The 2026-12-30 block (open dissents on Decisions 3 and 4) is cleared by the resume note. This walk folds the resolution.
- Fix pass 2 keeps that fold. It corrects the reader entry point, the workspace handoff, the worked example's name collision, and the ballot path. It does not implement the packages.

## Results

Steven resolved the two dissents, and this walk folded the ballot into `documentation/unified-model.md`. Decisions 1, 2, and 5 stay option A. Decision 3 validates structural edges only and allows model-level shared enumerations. Decision 4 errors in `CheckLinkedMachines` and on a complete `ReadUnified`, and warns when a partial read cannot see `Machine.Named`. Review round 1 showed that `UnifiedModelReading` cannot ride the existing `RamaniModelReader.Read` list, that `ModelWorkspace` drops the worked root and its contribution before `ModelIndex` runs, and that the abbreviated example called `ChartOfAccounts` ambiguous while declaring only the package. The spec now adds `ReadUnified` and `UnifiedCompilationReading`, leaves both `Read` overloads as fragment lists, records the workspace filter in the RFC evidence matrix, and requires the downstream app task to discover both files for the current tree and the comparison commit and to test that two-file case. The worked example declares class `ChartOfAccounts` beside the package, states that `Ledger` is the unique match, and `091-002` tests both cases and both pins. The ballot citation is task 091, `rfc/rfc.md` in that kitchen. Ordered children `091-001` through `091-004` still carry the implementation and land with this task. The runtime, Roslyn, and DevTools packages are not implemented here.

### Review disposition

Round 1 (general, effort 3) requested a fix pass for M1, M2, M3, and M4. Fix pass 2 applies those four corrections in `documentation/unified-model.md`, the RFC evidence matrix, and child tasks `091-002`, `091-003`, and `091-004`. See [framework](review/review-framework.md) and the host-generated [round 1 review](review/round-1/merged.md) and [verdict](review/round-1/verdict.json). The implementer reran the build and audit on the corrected tree. Both reviews used the recorded gates.

Round 2 (general, effort 2) verified the corrections against the existing reader signatures, the workspace evidence, the worked example and the child checklists. The disposition is **clean** after two rounds. Three bugs (M1–M3) and one nit (M4) are fixed, with zero suggestions, open findings or exceptions. See the host-generated [round 2 review](review/round-2/merged.md) and [verdict](review/round-2/verdict.json).

### How to validate

**Smoke**

Open `documentation/unified-model.md` and the tally in `rfc/rfc.md` beside this kitchen (the file next to `task.md`).

**Expect**

The tally status column says folded. The spec uses `Compose`, model-level `Currency` and `Side`, lifelines that are not `Depends` edges, and `ReadUnified(Compilation, MachineLinkResolution.Required)` for a complete read. `Read(Compilation)` and `Read(SemanticModel)` stay `IReadOnlyList<RamaniModelReading>`. Checklist item 5 in `task.md` is ticked. Kitchens `091-001`, `091-002`, `091-003`, and `091-004` each contain `Lands-with: 091`. `091-002` depends on `091-001`, `091-003` on `091-002`, and `091-004` on `091-003`. `091-002` names the unique `Ledger` match, the `ChartOfAccounts` collision, and both pins. `091-003` names `ReadUnified` and the mixed-fragment test. The spec's ballot sentence names task 091 and `rfc/rfc.md`, and it does not name a kanban column. `rfc/rfc.md` is present beside `task.md`. The evidence matrix has a `ModelWorkspace` row, and "Workspace discovery" requires the two-file current and comparison test.

**Automated**

`./bin/dev build` — exit 0, 0 Warning(s), 0 Error(s), elapsed 00:00:06.41 (2026-12-30). The log is `/tmp/task-091-fix2-build.log` and that file was read whole.
No test file was added or edited, and no production C# changed, so no test file was run.
`ganda repo audit --fix` — exit 0, 50 passed, 0 failed, 3 warnings (`build-code-style`, `build-settings`, `gitignore-scope`). Those three are the existing MSBuild and readme advisories. `--fix` changed no file.

Reference check at 2026-12-30T07:32:34Z. `documentation/unified-model.md` cites task 091 and `rfc/rfc.md` in that kitchen, and it names no kanban column. `rfc/rfc.md` is beside this kitchen's `task.md`. The ballot file links to the spec with `../../../../documentation/unified-model.md`, four levels up from `kanban/<column>/<kitchen>/rfc/`, so a later column move still resolves. This pass did not move the task.

**Not in scope:** implementing `TimeWarp.Ramani.Model`, the Roslyn reader, or the DevTools reader.

## Checklist additions

The parent checklist is unchanged. The findings added items on the child kitchens:

- `091-002`: unqualified `Ledger` resolves; unqualified `ChartOfAccounts` is the collision; `.AsPackage()` and `.AsClass()` pin it. The worked-example test covers the unique match, the collision, and both pins.
- `091-003`: both `Read` overloads stay fragment lists; `ReadUnified` returns `UnifiedCompilationReading`; one compilation that holds a fragment and a `Model.Named` chain is the mixed reader test.
- `091-004`: the seventh reader calls `ReadUnified`. Fragment readers keep calling `Read`.

## Spec corrections

- The brief says five diagram builders. `RamaniModelKind` has six values. `ObjectModel` is the sixth and stays out of this design. The five named in the brief are the ones the decisions cover.
- The brief's example paths `features/ledger/`, `features/rea-events/`, and `features/reconciliation/` are not on the task 016 tree. The package model binds those names as namespaces. The nine chains live in `financial-models/`.
- "Include edges only" on the use-case model was wrong. The file has 26 `Associate` edges and 6 `Include` edges. Corrected in the RFC evidence row.
