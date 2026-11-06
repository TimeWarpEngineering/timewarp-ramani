# Move Ramani BSM from taratibu repo to this repo

## Goal (implementer restatement)

This repo becomes the home of the Ramani behavioral state machine that is still built inside timewarp-taratibu. Bring the runtime, the source generator, the Pele diagram adapter, the Blazor component, their tests, the Mermaid parse harness those tests call, and the native AOT sample into `source/`, `tests/`, and `samples/`, and add those projects to the solution.

Leave `timewarp-ramani-taratibu` and `tests/timewarp-ramani-taratibu-tests` in timewarp-taratibu. They compile against Taratibu source (`ProvenanceHash` and the extended `JournalEntry`). The newest published `TimeWarp.Taratibu` package is `1.0.0-beta.10` (commit `cc0943b`, 2026-10-18) and does not have that surface, so a package reference does not build.

Keep the package ids and namespaces already on the moved projects (`TimeWarp.Ramani`, `TimeWarp.Ramani.Generators`, `TimeWarp.Ramani.Pele`, `TimeWarp.Ramani.Blazor`). `TimeWarp.Ramani` stays the machine package so task 001 can add class-model packages beside it. Do not edit task 001's kitchen and do not add class-model files.

`./bin/dev build` and `./bin/dev test` pass here. A follow-up task in timewarp-taratibu removes the moved projects and consumes the `TimeWarp.Ramani` package, and it leaves the journal adapter there.

History is a copy from taratibu commit `2556e87d5cb83007c670aed036ac9f9b341ac6af`. `git-filter-repo` is not on this machine, and the projects are several prefixes rather than one subtree, so a history rewrite is not practical.

## Description

Relocate the Ramani behavioral state machine (BSM) code from `timewarp-taratibu` into this repo (`timewarp-ramani`), which becomes its home.

Source in taratibu (`/home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-taratibu/master`):

- `source/timewarp-ramani` (runtime: Machine, StateMachineDefinition, builders, UML model under `uml/`)
- `source/timewarp-ramani-generators` (source generator)
- `source/timewarp-ramani-blazor` (state diagram component)
- `source/timewarp-ramani-pele` (graph model / diagram seam)
- `source/timewarp-ramani-taratibu` (IJournal integration; may stay in taratibu since it depends on it, decide during the move)
- `tests/timewarp-ramani-tests`, `tests/timewarp-ramani-pele-tests`, `tests/timewarp-ramani-taratibu-tests`
- `samples/ramani-aot-host`

Preserve git history where practical (`git subtree split` / `git filter-repo`), otherwise copy and note the taratibu commit it was taken from.

## Checklist

- [x] Decide which projects move (all `timewarp-ramani*` except possibly `-taratibu`) and record the decision in Notes
- [x] Bring source, tests, and sample into this repo's `source/`, `tests/`, `samples/` layout and add to the solution
- [x] Fix namespaces, package ids, and csproj references; taratibu-dependent pieces reference the taratibu NuGet package
- [x] `dev build` and `dev test` green here
- [x] Coordinate with task 001 (class model DSL spike) so the two do not collide on shared files
- [x] Follow-up task in taratibu to remove the moved projects and consume the `TimeWarp.Ramani` package instead (taratibu 071)

## Session

- Created: d4c18e2e-90bf-4131-8c9e-0d2568c9e41b (2026-11-05)
- Implementation: 2026-11-06
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1ad33-484a-7b10-9b36-11c41ff0b8c0, max-turns 500, Done — 2026-11-05T19:56:51Z
- Review oracle: claude-opus-5-5 (Claude Code headless, tw-implementation-review), effort 3, roster general, turn cap 200, 1 round, disposition clean — 2026-11-06
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session cfa65675-dadd-49f4-b0d7-9b677245e989, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-05T20:01:13Z

## Review

- Round 1: Done

## Notes

Related taratibu history: kanban/done/060-* (phases 1-5), 063-*, 064-*, 065 (first ramani release bump). Open taratibu tasks 066-001/002/007 and 068 touch ramani files; they should be re-homed here after the move.

### What moved

Copied from timewarp-taratibu commit `2556e87d5cb83007c670aed036ac9f9b341ac6af` (2026-11-04, `land kanban 067`). `git-filter-repo` is not installed here, and the projects are several prefixes, so history was not rewritten.

Moved, and added to `timewarp-ramani.slnx`:

- `source/timewarp-ramani` (`TimeWarp.Ramani`)
- `source/timewarp-ramani-generators` (`TimeWarp.Ramani.Generators`, packed inside `TimeWarp.Ramani`)
- `source/timewarp-ramani-pele` (`TimeWarp.Ramani.Pele`)
- `source/timewarp-ramani-blazor` (`TimeWarp.Ramani.Blazor`)
- `tests/timewarp-ramani-tests`, `tests/timewarp-ramani-pele-tests`
- `tests/mermaid-parse` (the Node harness the generator parse check calls)
- `samples/ramani-aot-host`

Package ids and namespaces are unchanged. `source/Directory.Build.props` version is `1.0.0-beta.19` because `TimeWarp.Ramani` `1.0.0-beta.18` is already on GitHub Packages from taratibu. `TimeWarp.Pele` `1.0.0-beta.1` restores from the `github-timewarp` source. Repo root finders in the tests look for `timewarp-ramani.slnx`.

### What stayed in taratibu

`source/timewarp-ramani-taratibu` and `tests/timewarp-ramani-taratibu-tests` stay. They call `ProvenanceHash` and the extended `JournalEntry` (`EventId`, `Timestamp`, `ResultHash`, `PreviousEntryHash`, `GateDecision`). The newest published `TimeWarp.Taratibu` is `1.0.0-beta.10` (commit `cc0943b`, 2026-10-18), whose `JournalEntry` only has `NodeId`, `Kind`, `Result`, and `NestPath`, and which has no `ProvenanceHash`. A package reference does not compile. No project in this repo references Taratibu.

`tests/mermaid-parse` is copied here and also stays in taratibu, because the routine flowchart check still uses it there.

Taratibu task 071 (published to `kanban/to-do/`) deletes the moved projects, keeps the journal adapter, and switches it to `PackageReference` `TimeWarp.Ramani` `1.0.0-beta.18`. It also says to re-file 066-001, 066-002, 066-007, and 068 on this repo.

### Task 001

Task 001 has no product files yet. This move owns the state-machine projects, `timewarp-ramani.slnx`, the package versions those projects need, `nuget.config`, `global.json`, `tests/Directory.Build.props`, the dev-cli GitHub Packages credential fill, and the workflow SDK / Node / NuGet credential steps. `TimeWarp.Ramani` stays the machine package. Task 001 should add `TimeWarp.Ramani.Classes*` as new projects beside these and should not rename `TimeWarp.Ramani`. Its kitchen was not edited. Shared files (`timewarp-ramani.slnx`, `Directory.Packages.props`) will need a merge when both branches land.

### Line cap

`.timewarp/line-cap-baseline.json` records the nine moved files that are over 500 lines, at the counts they had in taratibu (the same ratchet as taratibu task 069). A split that brings a file to 500 lines or below deletes that entry. Taratibu tasks 066-001, 066-002, and 066-007 are that work and should be re-filed here; 068 (per-state refuse) should be re-filed here too.

## Results

The behavioral state machine now builds and tests in this repo. `./bin/dev build` succeeded with 0 warnings and 0 errors (Release, net10 and net11). `RAMANI_REQUIRE_MERMAID=1 ./bin/dev test` passed 507 tests, 0 failed, 0 skipped (481 in `timewarp-ramani-tests`, 26 in `timewarp-ramani-pele-tests`). The dev runfile compiles (`dotnet run --file tools/dev-cli/dev.cs -- --help`).

`TimeWarp.Ramani.Pele` and `TimeWarp.Ramani.Blazor` were not on GitHub Packages (only `TimeWarp.Ramani` and `TimeWarp.Ramani.Taratibu` at `1.0.0-beta.18`). CI restore of `TimeWarp.Pele` needs this repo granted Actions read on that package. The journal adapter stays in taratibu until `TimeWarp.Taratibu` is published with `ProvenanceHash` and the extended `JournalEntry`. Taratibu task 071 is the removal follow-up.

### Review

- Rounds: 1. Roster: general. Effort: 3 (by-diff budget, 41817 lines).
- Final counts: bug 0, suggestion 0, nit 0. Open 0, fixed 0, wontfix 0.
- Disposition: **clean**. No wontfix entries and no escalations.
- The reviewer diffed the copied trees against taratibu `2556e87d`. The only differences are the intended edits: the repo-root finders, the dropped `ReferenceTaratibu` opt-outs, and two wording changes. The reviewer reran build (0 warnings, 0 errors), `RAMANI_REQUIRE_MERMAID=1` test (507 passed, 0 failed, 0 skipped), and pack. The `TimeWarp.Ramani` package contains `analyzers/dotnet/cs/TimeWarp.Ramani.Generators.dll`.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

### How to validate

Smoke: from this worktree, `./bin/dev build`, then `RAMANI_REQUIRE_MERMAID=1 ./bin/dev test`. The private `TimeWarp.Pele` restore needs `NuGetPackageSourceCredentials_github-timewarp` ( `./bin/dev` fills it from `gh auth token` once the runfile that contains `GitHubPackagesRestore` is the binary; the pre-change `./bin/dev` does not, so export the variable or run the runfile).

Expect: build succeeded, 0 warnings, 0 errors. Tests passed, 507 succeeded, 0 failed, 0 skipped. The Mermaid parse check runs (it is not skipped) when `tests/mermaid-parse/node_modules` is installed (`npm ci --prefix tests/mermaid-parse`).
