## Session

2026-12-30 • Implement composed model reading in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T11:06:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 86d8f8ff-9e34-4931-bf98-654569525cf3, max-turns 120, artifacts verdict.json — 2026-12-30T11:09:58Z
- Implement fix 2 addressed review round 1 findings M1 through M9.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T11:16:28Z

- Implement fix 3 addressed round 2 finding M10.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T11:21:36Z

## Goal (implementer restatement)


Teach `TimeWarp.Ramani.Roslyn` to read a `Model.Named` chain, including `Compose` method groups in other trees of the same `Compilation`. Publish one `UnifiedModelReading` per model from a new entry point. Each view is a `ModelViewReading` with its own `CanRender` and `Render()`. Do not name the new type `ModelReading`, and do not hang every view off one `RamaniModelReading.Render()`.

`RamaniModelReader.Read(Compilation)` and `Read(SemanticModel)` keep returning `IReadOnlyList<RamaniModelReading>` and keep returning only the six fragment kinds. `UnifiedModelReading` is not a `RamaniModelReading`, so it is not an element of that list. DevTools fragment readers call `Read(SemanticModel)` and stay on that list. Do not add `MachineLinkResolution` to either `Read` overload.

Add `RamaniModelReader.ReadUnified(Compilation, CancellationToken = default)` and `ReadUnified(Compilation, MachineLinkResolution, CancellationToken = default)`. Both return `UnifiedCompilationReading`. `Fragments` is the list `Read(compilation)` returns, in that order. `Models` is one `UnifiedModelReading` per composed model. The overload without `MachineLinkResolution` is the partial read. `ReadUnified(compilation, MachineLinkResolution.Required)` is the complete read. A `ModelViewReading` is reached only from `UnifiedModelReading`. It is not inserted into `Read` or into `Fragments`.

A missing `Compose` target is an error and no view draws. A missing `Machine.Named` chain is a warning on the default partial read and an error when the caller passes `MachineLinkResolution.Required` to `ReadUnified`. A chain that is present and whose state ids differ is an error in both modes.

The contract is `documentation/unified-model.md`, section "Readers", plus the reader rows of "Diagnostics the implementer allocates".

- Add `RamaniModelKind.Model`
- `Read(Compilation)` and `Read(SemanticModel)` stay `IReadOnlyList<RamaniModelReading>` and return no `UnifiedModelReading`
- `ReadUnified` returns `UnifiedCompilationReading`: `Fragments` matches `Read`, and `Models` has one `UnifiedModelReading` per composed model
- Follow a `Compose` method group into another tree. A method group in any other argument stays RMR002
- Reject a contribution body that is not one fluent chain, a repeated `Compose` of the same method, and a cycle on the compose stack
- A `Build()` nested inside a contribution is not a second top-level model
- Element spans carry the contribution file on `RamaniSourceSpan.FilePath`
- Partial read: absent machine is a warning, that state view has `CanRender` false, and class views still draw
- `MachineLinkResolution.Required`: absent machine is an error
- Unresolved `Compose`: every view has `CanRender` false and the host is not given a partial SVG
- Fragment readers and their one-file behavior stay as they are
- Multi-file reader tests cover a resolved `Compose`, an unresolved `Compose`, a partial missing machine, and a `Required` missing machine
- A mixed-fragment and unified-model test: one compilation holds a standalone fragment chain and a `Model.Named` chain. `Read` returns the fragment only. `ReadUnified.Fragments` is that same list. `ReadUnified.Models` contains the unified reading

- M1 and M6: reject foreign trees and report binding errors at the contribution call.
- M2: keep profiled models drawable and cover public builder methods.
- M3 and M7: explain multiple selections and preserve projected source links.
- M4 and M5: keep unreadable machine and model roots visible with their diagnostics.
- M8 and M9: update Design regions and the static reader glossary.
- M10: Keep unbound Machine.Named chains out of Read and Fragments so DevTools preserves compiler errors. Forward RMR003 to the linked unified view and cover both readers.

## Results

Added `ReadUnified` to follow static contributions across Roslyn syntax trees and expose model ownership, source spans, links and independently drawable views. Both existing `Read` overloads keep their fragment-only behavior. Invalid composition disables all views. A missing machine affects its own state view and reports a warning for partial reads or an error for required reads.

The reader reports missing source for contributions in referenced projects and points binding failures to the failing call. It preserves machine diagnostics, exposes projected source locations, and explains multi-definition selections with RMR015. Generic operations retain their signatures. Profile applications and record-dependent conditions warn with RMR001 so the diagram remains available.

Unbound machine roots stay out of fragment readings so DevTools can display the compiler error. Unified replay collects machine candidates across all trees before linking views and reports RMR003 on the affected state view.

### How to validate

- `./bin/dev build` passed with zero errors and 22 warnings in unchanged files after correcting a local identifier.
- Smoke `tests/timewarp-ramani-roslyn-tests/reader/unified-models.cs` with `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-class UnifiedModels_Given_`. All 15 passed.
- Smoke `tests/timewarp-ramani-roslyn-tests/reader/replay-coverage.cs` with `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-class ReplayCoverage_Given_`. One passed.
- Smoke `tests/timewarp-ramani-devtools-tests/reader/diagram-readers.cs` with `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests`. All 19 passed, including `ChainThatDoesNotBind_Should_BeAReadingWithTheCompilerErrors`.
- Expect CS0103 in DevTools for an unknown name expression. An unbound machine with a known name produces RMR003 on its linked view in both modes and no fragment.
- All three files are project tests without a standalone JARIBU_MULTI guard. CI runs them with the project.
- Expect SVG for valid projections of all five kinds, source links to contribution files, RMR010 for foreign or absent contributions, RMR003 at unbound calls, and SM012 for an unresolved state enum. RMR015 names the affected view and selections. The public method coverage test checks each builder's dispatch cases.
- `ganda repo audit --fix` passed 50 checks with zero failures and three warnings on build code style, build settings and gitignore scope.

### Review disposition

- Outcome: accepted-exceptions after three rounds, effort 2, roster `general`. No finding is open.
- Final counts: 6 bugs fixed (M1 to M5, M10), 3 suggestions fixed (M6 to M8), 1 nit fixed (M9), 1 nit wontfix (M11).
- M11 wontfix, decided by the reviewer: a typed operation left without `Done()` drops out of a composed model with no diagnostic. The trigger is constructed. No org repo has a composed model written that way.
- Records: `review/review-framework.md` and `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Blocked — open M10
- Round 3: Done
## Notes

The existing Pele sequence and state writers each render one definition. Views selecting multiple interactions or multiple machines expose their projection but have `CanRender` false and report RMR015. The unified reader skips profiles, stereotypes and executable operation conditions without loading target code.
