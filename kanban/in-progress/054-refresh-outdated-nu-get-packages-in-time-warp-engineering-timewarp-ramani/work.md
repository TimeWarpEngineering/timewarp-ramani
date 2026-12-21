# Work — 054 Refresh outdated NuGet packages

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani (filter TimeWarp*).
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only).
- TimeWarp.Builder 2.1.0-beta.2 -> 2.1.0-beta.3 (library).
- TimeWarp.Pele 1.0.0-beta.7 -> 1.0.0-beta.8 (library).
- TimeWarp.Taratibu 1.0.0-beta.26 -> 1.0.0-beta.28 (library).
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only).
- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (dev-only).
- TimeWarp.DevTools.Diagrams 1.0.0-beta.6 -> 1.0.0-beta.8 (library).
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix the rest (never name a text-deleting id such as TWA0053).
- Edit Directory.Packages.props in this repo only.
- Set `<Version>` in source/Directory.Build.props from 1.0.0-beta.33 to 1.0.0-beta.34 (suffix -beta.N).

## Review

- Round 1: Done

## Notes

- After the bump, the only new diagnostic id was TWA0023 (build: 2 sites on master, 1549 after the bump, 5 of them
  errors in `samples/ramani-aot-host`). TimeWarp.SourceGenerators 1.0.0-beta.23 now checks lambda, anonymous-method
  and local-function parameters (timewarp-source-generators 055-002).
- `ganda repo fix TWA0023 --dry-run`: "no code fix in the project's analyzer packages", 0 files would change. The
  TWA0023 code fix is timewarp-source-generators task 054 (backlog). Every site was hand-fixed: a throwaway
  Roslyn script outside the repo (SymbolFinder references, conflict check against visible and nested names)
  renamed 1540 lambda parameters to their type stem (`s` -> `stateBuilder`, `ctx` -> `taskTransitionContext`,
  `phase` -> `phaseEnumerationBuilder`). Nested StateBuilder lambdas that would shadow an outer one take the
  state name as prefix (`awaitingMergeStateBuilder`). The 8 sites that clashed with the local declared in the same
  statement were named by hand (`candidateDiagnostic`, `candidateClassModelTag`). Only lambda parameters
  changed: no public member, field, or method parameter was renamed.
- The one TWA0023 site left (`Mode` on `SizingProfile.Sized` in tests/timewarp-ramani-classes-tests/profiles/profile-application.cs)
  was already reported on master. It is a record positional parameter, so its name is the stereotype tag name. It is not from this bump, so it stays.
- Generator snapshots under tests/timewarp-ramani-tests/generator/snapshots embed the example machines' lambda text
  and a machine-definition hash of it; both follow the renames and were accepted. `ExampleClaimCommandAcrossRegions_Should_ReportSM011`
  searches the example source for the `.State(TaskStore.Unclaimed, ...)` text; its constant now uses `stateBuilder`.
- `ganda repo audit --fix` also bumped TimeWarp.Nuru and TimeWarp.Nuru.DevCli 4.0.0-beta.26 -> 4.0.0-beta.27 and
  TimeWarp.Terminal 2.0.0-beta.9 -> 2.0.0-beta.10 (released after the wave minted this task). Committed as the audit's baseline.

## Results

Bumps the TimeWarp packages the wave listed (Build.Tasks 2.0.1-beta.4, Builder 2.1.0-beta.3, Pele 1.0.0-beta.8,
Taratibu 1.0.0-beta.28, SourceGenerators 1.0.0-beta.23, Terminal, DevTools.Diagrams 1.0.0-beta.8), plus the audit's
Nuru/Nuru.DevCli 4.0.0-beta.27 and Terminal 2.0.0-beta.10, and sets the source version to 1.0.0-beta.34.
SourceGenerators beta.23 widens TWA0023 to lambda parameters with no code fix, which added 1547 warnings and 5 errors.
All of them are fixed by renaming lambda parameters to their type stem across source, tests and samples. No public API name changes.
The generator snapshots that embed the example lambdas and their definition hashes are re-accepted. The build
diagnostics now match master exactly (TWA0023 2, TWA0053 12, TW0007 538, RS2000 34, CM004 2).

### How to validate

Smoke: `./bin/dev build`, then run any test project, for example
`(cd tests/timewarp-ramani-tests && ./bin/Release/net11.0/timewarp-ramani-tests)`.
Expect: the build succeeds with 0 errors and only the two TWA0023 warnings master already has
(`grep -c TWA0023` on the build output). The tests pass with no `*.received.*` file left under `tests/`.

Gates (final tree):

- `./bin/dev build` — succeeded, 0 errors; diagnostic counts equal master's.
- Edited test files are not standalone runfiles (no `#if !JARIBU_MULTI` guard), and `./bin/dev test` has no `files`
  parameter. Each test project's built executable was run once to accept snapshots, and again on the final tree:
  - tests/timewarp-ramani-tests — 575 passed, 0 failed
  - tests/timewarp-ramani-classes-tests — 219 passed, 0 failed
  - tests/timewarp-ramani-devtools-tests — 17 passed, 0 failed
  - tests/timewarp-ramani-interactions-tests — 35 passed, 0 failed
  - tests/timewarp-ramani-packages-tests — 47 passed, 0 failed
  - tests/timewarp-ramani-pele-tests — 42 passed, 0 failed
  - tests/timewarp-ramani-roslyn-tests — 20 passed, 0 failed
  - tests/timewarp-ramani-taratibu-tests — 32 passed, 0 failed
  - tests/timewarp-ramani-usecases-tests — 45 passed, 0 failed
- `ganda repo audit --fix` — first run 45 passed, 0 failed, 1 warning (glossary-stale: "Tagged value"). Its fix (the
  Nuru and Terminal pins) is committed. Rerun on the committed tree: 46 passed, 0 failed, 0 warnings.

### Review disposition

Round 1 is clean (general, effort 3). There were 0 bugs, 0 suggestions, and 0 nits, with 0 open, fixed, or waived. The goal restatement matches the task. Pins and `<Version>` 1.0.0-beta.34 match, and the audit's later Nuru 4.0.0-beta.27 and Terminal 2.0.0-beta.10 pins are the committed baseline. The TWA0023 rename is identifier-only, including interpolated names and the example-source search string. Snapshot hash updates follow the definition hash, which covers lambda parameter names and body tokens. The recorded build, per-project test runs, and audit cover the change. See `review/review-framework.md`. The host writes `review/round-1/` from this round.

## Refactor proposal

None. timewarp-source-generators task 054 (TWA0023 code fix) matches this bump's trigger, "a later release widens TWA0023". With that fix, the next widening could go through `ganda repo fix` instead of a script.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e6e1db06-97ee-4c69-a171-1193e574e36b, max-turns 500, Done — 2026-12-21T21:35:00Z
- Review oracle round 1, general, effort 3, Grok 4.7, session 01a29a87-ebcd-76d0-a8b2-41624da29596, turn cap 200. Reviewed 672082b5bee6947703a93c54a4debd3bce1bb411. Disposition clean. 2026-12-22
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29a87-ebcd-76d0-a8b2-41624da29596, max-turns 200, artifacts verdict.json — 2026-12-21T21:59:56Z
