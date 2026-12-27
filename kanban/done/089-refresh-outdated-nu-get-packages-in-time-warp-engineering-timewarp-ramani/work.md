## Session

- Implementation for wave 20261227T201055Z-924303, task 089.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T21:51:47Z
- Review oracle, round 1: reviewer (Claude Code, vendor anthropic, model claude-opus-5-6), effort 2, axis general.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a0907db2-a1db-4d98-9df8-b6e874ccc4a8, max-turns 120, artifacts verdict.json — 2026-12-27T21:55:29Z

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-ramani.
- Filter: TimeWarp.*
- Outdated:
- TimeWarp.Amuru 3.0.0-beta.18 -> 3.0.0-beta.19 (dev-only: tests/Directory.Build.props)
- TimeWarp.Amuru.Tools 3.0.0-beta.18 -> 3.0.0-beta.19 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Pele 1.0.0-beta.8 -> 1.0.0-beta.9 (library: source/timewarp-ramani-classes-pele/timewarp-ramani-classes-pele.csproj has no PrivateAssets=all)
- TimeWarp.SourceGenerators 1.0.0-beta.23 -> 1.0.0-beta.24 (dev-only: PrivateAssets=all on Directory.Build.props)
- TimeWarp.Terminal 2.0.0-beta.10 -> 2.0.0-beta.11 (dev-only: tests/Directory.Build.props)
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Version: set <Version> in source/Directory.Build.props from 1.0.0-beta.37 to 1.0.0-beta.38 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Review

- Round 1: Done

## Notes

- The first build reported 91 compiler errors after the Pele update. The bump is commit 342697e.
- Ran `ganda repo fix <ID> --dry-run` for CS0029, CS0103, CS0117, CS0246, CS1061, CS1503, TW0007 and TWA0023. All reported zero files to change. Adapted the remaining Pele sites and renamed lambda parameters in RolesModel by hand.
- Tasks 052, 054, 067 and 079 document existing warnings. An experimental move of existing local imports caused ambiguous names, so those imports stayed in place. Preserved the intentional CM004 fixture, existing release tracking and comment warnings, and the existing Mode test property. No suppression added.

## Results

Refresh Amuru, Amuru.Tools, Pele, SourceGenerators and Terminal for Ramani 1.0.0-beta.38. Adapt the diagram writers, generated state factories and Roslyn reader to Pele beta.9's typed directions, state and sequence APIs, relation markers and keyed collections. Keep public direction options as strings and preserve caller render options using record copies. Use Amuru run targets for the demo and CLI self-install and pass the numeric run ID to artifact download. All existing diagram snapshots matched.

### How to validate

Smoke with `./bin/dev build`, then run each affected test executable from its project directory with `./bin/Release/net11.0/<project-name>`. Expect a successful build, passing tests and no new `*.received.*` snapshots.

- `./bin/dev build` passed with zero errors after the API changes. Existing warnings remain.
- `./bin/dev --capabilities` has no test files parameter. None of the edited test files has a standalone `#if !JARIBU_MULTI` guard. CI runs them in their projects. Local Release executables ran serially with 433 tests passed and none skipped or failed.
- `(cd tests/timewarp-ramani-classes-tests && ./bin/Release/net11.0/timewarp-ramani-classes-tests)` passed all 234 tests.
- `tests/timewarp-ramani-classes-tests/examples/roles-model.cs` covered by the passing project run.
- `tests/timewarp-ramani-classes-tests/fixture/class-snapshots.cs` covered by the passing project run.
- `tests/timewarp-ramani-classes-tests/pele/navigability-notation.cs` covered by the passing project run.
- `(cd tests/timewarp-ramani-interactions-tests && ./bin/Release/net11.0/timewarp-ramani-interactions-tests)` passed all 34 tests.
- `tests/timewarp-ramani-interactions-tests/pele/activations.cs` covered by the passing project run.
- `tests/timewarp-ramani-interactions-tests/pele/sequence-snapshots.cs` covered by the passing project run.
- `(cd tests/timewarp-ramani-packages-tests && ./bin/Release/net11.0/timewarp-ramani-packages-tests)` passed all 48 tests.
- `tests/timewarp-ramani-packages-tests/pele/package-diagram.cs` covered by the passing project run.
- `(cd tests/timewarp-ramani-pele-tests && ./bin/Release/net11.0/timewarp-ramani-pele-tests)` passed all 43 tests.
- `tests/timewarp-ramani-pele-tests/adapter/generated-diagram.cs` covered by the passing project run.
- `tests/timewarp-ramani-pele-tests/fixture/snapshots.cs` covered by the passing project run.
- `(cd tests/timewarp-ramani-roslyn-tests && ./bin/Release/net11.0/timewarp-ramani-roslyn-tests)` passed all 26 tests.
- `tests/timewarp-ramani-roslyn-tests/reader/machine-statements.cs` covered by the passing project run.
- `(cd tests/timewarp-ramani-usecases-tests && ./bin/Release/net11.0/timewarp-ramani-usecases-tests)` passed all 48 tests.
- `tests/timewarp-ramani-usecases-tests/pele/use-case-snapshots.cs` covered by the passing project run.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after the initial audit found CS1061 and CS1503 in the CLI. The rebuilt CLI also passed the build. No test files reference RunCommand or WorkflowCommand.
- `ganda repo audit --fix` passed after the CLI fix with 48 checks passed, zero failures and two advisories (build-code-style and written-paths for _Imports.cs).

### Review

- Round 1, effort 2, roster `general`, commit a94e104. Findings: 0 bug, 0 suggestion, 0 nit.
- Disposition: `clean`. The restatement matches the task.
- The gates were not re-run. One targeted probe outside the repository checked a suspected break: Jaribu beta.27 and Nuru beta.31 are compiled against Amuru beta.18, and beta.19 moved the builder methods they call to a generic base class. Calls compiled against beta.18 ran correctly on beta.19.
- Files: `review/review-framework.md` and `review/round-1/`.
