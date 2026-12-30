## Session

- Implementation under ganda task work 091-004 on 2026-12-30.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T11:32:37Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d13597a1-a8bb-4645-8f47-ac03c83d3b94, max-turns 120, artifacts verdict.json — 2026-12-30T11:35:45Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T11:39:03Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T11:43:46Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T11:49:35Z

## Goal (implementer restatement)

- Draw one DevTools diagram per model view
- Register a seventh Ramani reader in `AddRamaniDiagrams`. That reader calls `RamaniModelReader.ReadUnified` on the file's compilation. It does not look for a unified model in the list `Read` returns. Each `ModelViewReading` becomes one DevTools diagram entry and one SVG, produced by filtering the lowered definition and calling the existing Pele writer. The entry name carries the model name and the view name. Fragment readers keep calling `Read`.
- An unresolved `Compose` is an error reading: diagnostics are set and no SVG pretends to be the whole model. A one-file `Model` chain with no `Compose` still reads. Fragment readers keep their one-file behavior.
- The contract is `documentation/unified-model.md`, section "Readers". This task stops at `TimeWarp.Ramani.DevTools`. Model Explorer's tree and `Related` panel change in `timewarp-dev-tools-app`, in a task filed there after 091 merges.
- `AddRamaniDiagrams` registers the model reader beside the six fragment readers. The model reader calls `ReadUnified`. Fragment readers keep calling `Read`
- One diagram entry per view, each calling the existing writer for that `ViewKind`
- A state-machine view renders from the linked machine chain when the compilation has it, and does not render when that view's `CanRender` is false
- Unresolved `Compose` produces no SVG
- A model with no `Compose` still produces one SVG per view
- Fragment readings are unchanged, including repositories that have no `Model`
- Update `source/timewarp-ramani-devtools/readme.md` to describe the seventh reader and the per-view entry
- One-file DevTools compilations stay partial machine resolution.
- Leave `Lands-with: 091` in place.

## Fix pass 2

- M1 Keep unbound model roots visible and exclude contribution methods.
- M2 Check the entire root and the view’s contribution chain for syntax errors.
- M3 Show warning-only readings when no view survives.
- M4 Clarify where lifeline references work.

## Fix pass 3

- M5 Collect syntax errors from the root chain and every contribution the model composes in this file. Give that set to every view and to the no-views root entry.
- M6 Let Roslyn decide which bound Model.Named roots to skip inside contributions.

## Fix pass 4

- M7 Report syntax errors from a local linked machine only on the view that uses it.
- M8 Run and record UnifiedModels_Given_, DiagramReaders_Given_ and ModelViews_Given_ after the fix.

## Results

DevTools now lists each unified model view under Model Views as `model — view`. The seventh reader uses `ReadUnified` and the existing per-view Pele writers. A missing machine or a syntax error in its local chain disables only the view that uses it. An unresolved contribution reports diagnostics without drawing a partial model, even when the missing contribution hides all views. DevTools keeps unbound roots and skipped-view warnings visible. Syntax errors in the root or any contribution it composes in the file prevent drawing every view of that model. Unrelated models still render. DevTools uses Roslyn’s root classifier to distinguish unbound chains from deliberately omitted roots. The readme limits lifeline references to interaction fragments. The six fragment readers continue to use `Read`.

### How to validate

- Smoke — Read the Books fixture in `tests/timewarp-ramani-devtools-tests/reader/model-views.cs` with and without the Door chain, then try a missing contribution.
- Expect — Core shows Entry and omits Hidden. Lifecycle shows Open only with Door present. Without Door, Lifecycle reports RMR012. A missing contribution reports RMR010 and produces no SVG.
- `./bin/dev build` passed with zero errors and zero warnings on the final incremental build.
- `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests` passed all 23 tests. Neither changed file has a standalone `#if !JARIBU_MULTI` guard. CI runs them in the project.
- `tests/timewarp-ramani-devtools-tests/reader/model-views.cs` passed in the project, including filtering, machine resolution, missing contributions and fragment isolation.
- `tests/timewarp-ramani-devtools-tests/reader/provider-registration.cs` passed in the project, including repeated registration and sidebar ordering.
- `ganda repo audit --fix` passed with 50 checks passed, zero failures and three warnings (build-code-style, build-settings, gitignore-scope).

#### Fix pass 2

- Smoke — Try an unbound model root, a nonconstant view name and a missing comma after a view in the root or contribution.
- Expect — The unbound root keeps compiler diagnostics, a skipped view reports RMR001 and each broken chain reports CS1003 once without an SVG. Clean models without views and roots inside contribution methods stay out of the sidebar.
- `./bin/dev build` passed with zero warnings and zero errors after correcting identifier names.
- The test command has no files parameter and these files have no standalone Jaribu guard. CI runs them in their projects. Local runs used the Release net11.0 project executables.
- `tests/timewarp-ramani-devtools-tests/reader/model-views.cs` — `timewarp-ramani-devtools-tests --filter-class ModelViews_Given_` passed 7/7.
- `tests/timewarp-ramani-devtools-tests/reader/diagram-readers.cs` — `timewarp-ramani-devtools-tests --filter-class DiagramReaders_Given_` passed 17/17.
- `tests/timewarp-ramani-roslyn-tests/reader/unified-models.cs` — `timewarp-ramani-roslyn-tests --filter-class UnifiedModels_Given_` passed 15/15.
- `ganda repo audit --fix` passed 50 checks with zero failures and three warnings (build-code-style, build-settings, gitignore-scope).

#### Fix pass 3

- Smoke — Omit a comma in a composed package with the view on the root or a sibling contribution. Try a nested broken contribution on a model without views alongside a clean model.
- Expect — Each affected entry shows one CS1003 and no SVG. The independent model still draws. A bound root inside a contribution stays hidden.
- `./bin/dev build` passed with zero errors and 27 warnings in unchanged files (TW0007, RS2000, TWA0053).
- `tests/timewarp-ramani-devtools-tests/reader/model-views.cs` — `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests --filter-class ModelViews_Given_` passed 8/8. The CLI has no test files parameter and the file has no standalone Jaribu guard. CI runs the project.
- `ganda repo audit --fix` passed 50 checks with zero failures and three warnings (build-code-style, build-settings, gitignore-scope).

#### Fix pass 4

- Smoke — In the Books fixture, leave the Door transition guard at `c.` and read both views.
- Expect — Core draws without diagnostics. Lifecycle reports one CS1001 and has no SVG.
- `./bin/dev build` passed with zero errors and 27 warnings in unchanged files.
- The CLI has no test files parameter. These files have no standalone Jaribu guard, so the following runs use project executables. CI runs the projects.
- `tests/timewarp-ramani-roslyn-tests/reader/unified-models.cs` — `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests --filter-class UnifiedModels_Given_` passed 15/15.
- `tests/timewarp-ramani-devtools-tests/reader/diagram-readers.cs` — `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests --filter-class DiagramReaders_Given_` passed 17/17.
- `tests/timewarp-ramani-devtools-tests/reader/model-views.cs` — `tests/timewarp-ramani-devtools-tests/bin/Release/net11.0/timewarp-ramani-devtools-tests --filter-class ModelViews_Given_` passed 9/9.
- `ganda repo audit --fix` passed 50 checks with zero failures and three warnings (build-code-style, build-settings, gitignore-scope).

### Review disposition

- Clean after four rounds with one `general` reviewer (effort 2). No findings are open and none were accepted as exceptions.
- Fixed: five bugs or suggestions (M1, M2, M3, M5, M7) and three nits (M4, M6, M8).
- Records: `review/review-framework.md` and `review/round-1/` to `review/round-4/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Blocked — open M5, M6
- Round 3: Blocked — open M7, M8
- Round 4: Done
