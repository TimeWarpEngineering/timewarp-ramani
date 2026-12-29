## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani.
- Filter: TimeWarp.Pele
- Outdated:
- TimeWarp.Pele 1.0.0-beta.9 -> 1.0.0-beta.10 (library: source/timewarp-ramani-classes-pele/timewarp-ramani-classes-pele.csproj has no PrivateAssets=all)
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.38 to 1.0.0-beta.39 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- 2026-12-29 · Implement task 090 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T10:55:47Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3dd7592f-91eb-4ffb-b5fc-530a0e49b4bb, max-turns 120, artifacts verdict.json — 2026-12-29T10:58:09Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T11:02:08Z

## Results

Updated TimeWarp.Pele from 1.0.0-beta.9 to 1.0.0-beta.10 and set Ramani to 1.0.0-beta.39 for the release wave. Refreshed the ledger and roster SVG snapshots for the new layout. In the ledger, `Accounts 1..*` and `Account 1` now overlap each other and the AssetAccount generalization beside Account. Their baselines are only 6 units apart at font size 13. [Pele task 089](https://github.com/TimeWarpEngineering/timewarp-pele/tree/cac72b231d010896bd5ab6fdf25285b683ee53c2/kanban/to-do/089-prevent-overlapping-role-labels-on-edges-sharing-a-class-side) tracks the layout fix. Both class model dumps still match, and XML comparisons confirmed unchanged labels, element counts and CSS class counts. Adapted release tooling to the audit-installed Nuru.DevCli beta.33 using its typed CI run lookup and the version handler’s own failure reporting.

### How to validate

Smoke — run `./bin/dev build`. Expect a successful build and TimeWarp.Pele/1.0.0-beta.10 in the classes adapter project.assets.json. Both passed with 0 errors and 285 build warnings. No new diagnostic IDs attributable to the bump were identified.

Smoke — run the filtered project executables below from the repository root. Expect 52 passing tests and no snapshot differences. These test files lack the `#if !JARIBU_MULTI` standalone guard. CI runs the full projects. The first classes run failed only the two SVG comparisons, then passed after updating those fixtures.

`tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-tag Pele` passed 19 tests.

- `tests/timewarp-ramani-classes-tests/pele/class-diagram-snapshots.cs` passed.
- `tests/timewarp-ramani-classes-tests/pele/ledger-diagram.cs` passed.
- `tests/timewarp-ramani-classes-tests/pele/ledger-object-diagram.cs` passed.
- `tests/timewarp-ramani-classes-tests/pele/navigability-notation.cs` passed.
- `tests/timewarp-ramani-classes-tests/pele/operations-compartment.cs` passed.
- `tests/timewarp-ramani-classes-tests/pele/stereotype-notation.cs` passed.
- `tests/timewarp-ramani-classes-tests/pele/unsafe-id.cs` passed.

`tests/timewarp-ramani-interactions-tests/bin/Release/net11.0/timewarp-ramani-interactions-tests --filter-tag Pele` passed 6 tests.

- `tests/timewarp-ramani-interactions-tests/pele/activations.cs` passed.
- `tests/timewarp-ramani-interactions-tests/pele/sequence-diagram-snapshots.cs` passed.

`tests/timewarp-ramani-usecases-tests/bin/Release/net11.0/timewarp-ramani-usecases-tests --filter-tag Pele` passed 3 tests.

- `tests/timewarp-ramani-usecases-tests/pele/ledger-diagram.cs` passed.
- `tests/timewarp-ramani-usecases-tests/pele/use-case-diagram-snapshots.cs` passed.

`tests/timewarp-ramani-pele-tests/bin/Release/net11.0/timewarp-ramani-pele-tests --filter-tag Adapter` passed 24 tests.

- `tests/timewarp-ramani-pele-tests/adapter/example-diagrams.cs` passed.
- `tests/timewarp-ramani-pele-tests/adapter/generated-diagram.cs` passed.

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` succeeded after migrating the release commands. No tests reference WorkflowCommand directly.
- `./bin/dev check-version --strict` passed for all 14 packages. Expect one prerelease increment above beta.38.
- The build and all four filtered suites passed again after the audit dependency updates. The release pipeline itself was not run.
- `ganda repo audit --fix` initially failed verify-build on removed Nuru.DevCli APIs (CS0103 and CS1061). After migration it passed 50 checks with no failures and three warnings (build-code-style, build-settings, gitignore-scope).

#### Round 1 fixes

- M1 — Published timewarp-pele task 089 with the ledger reproduction and a request for cross-edge label checks in ClassLayoutSpec. Kept beta.10 and the generated SVG unchanged.
- M2 — Removed the stale editorconfig explanation and unused RCS1046 and RCS1194 suppressions from the dev CLI.
- Smoke — `dotnet run --file tools/dev-cli/dev.cs -- self-install` succeeded. `./bin/dev build` passed with 0 warnings and 0 errors.
- `tests/timewarp-ramani-classes-tests/pele/class-diagram-snapshots.cs` — `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests --filter-method Ledger_Should_MatchTheSnapshots` passed 1 of 1. Expect the model and SVG to match the fixtures, including the known overlap.
- `ganda repo audit --fix` removed both CLI entries from the suppression baseline. 50 checks passed, 0 failed, with warnings for build-code-style, build-settings and gitignore-scope.

### Review

- Round 1 (effort 2, roster `general`, reviewed 0ce2f79): 1 bug open (M1), 1 nit open (M2), 1 nit wontfix (M3, constructed trigger).
- Round 2 (effort 1, roster `general`, reviewed 48582a4): M1 and M2 fixed, M3 still wontfix, no new findings. Final counts: 0 open, 2 fixed (1 bug, 1 nit), 1 wontfix (nit).
- Disposition: `accepted-exceptions`. Records are in `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
- M1: the refreshed ledger snapshot pins two role labels drawn on top of each other (`Accounts 1..*` and `Account 1`), a layout defect in Pele beta.10. These Results now state it, and timewarp-pele task 089 tracks the layout fix. The overlap itself still ships in beta.39.
- M2: a comment in `tools/dev-cli/Directory.Build.props` cited an `.editorconfig` rule this change removed. The comment and both unused suppressions are gone.
- M3 (wontfix): a missing `gh` binary is reported as a failed `gh run list`. No org machine or runner is known to lack `gh`, and the release still stops before any push.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
