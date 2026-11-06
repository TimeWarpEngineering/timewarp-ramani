# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** branch `task/009-…` HEAD `11dd665` vs `master`: the adapter source and tests trees,
both csproj files, `Directory.Packages.props`, `nuget.config`, `timewarp-ramani.slnx`,
`source/Directory.Build.props`, `.github/workflows/workflow.yml`, `tools/dev-cli/*.cs` comments.

## Summary

The change copies the Ramani journal adapter and its tests from timewarp-taratibu and switches
the Taratibu dependency from a project reference to the pinned `TimeWarp.Taratibu` 1.0.0-beta.18
package. Risk is low. The copy matches the source, the package wiring is narrow, and every gate
passes on re-run. No issues found.

## Verification (re-run by the reviewer)

- `diff -r -x bin -x obj` against timewarp-taratibu master `794f6d9` for both trees: the only
  differences are in the two csproj files. `../timewarp-taratibu/timewarp-taratibu.csproj` becomes
  `PackageReference TimeWarp.Taratibu` in the adapter. The test project adds its own
  `PackageReference TimeWarp.Taratibu`, which replaces the blanket `ReferenceTaratibu` item from
  taratibu's `tests/Directory.Build.props`. Comments were updated to match. No C# file changed.
- `tests/Directory.Build.props` has no Taratibu reference. No other test project takes the package.
- `TimeWarp.Taratibu` 1.0.0-beta.18 nuspec has empty dependency groups (net10.0, net11.0), so it
  brings in no second copy of `TimeWarp.Ramani`.
- `nuget.config`: an exact `TimeWarp.Taratibu` pattern under `github-timewarp` outranks nuget.org `*`.
- `./bin/dev build`: succeeded, 0 errors. The one warning is CM004 in classes-tests, which was
  there before this change.
- `RAMANI_REQUIRE_MERMAID=1 ./bin/dev test`: total 568, failed 0, skipped 0. The
  `timewarp-ramani-taratibu-tests` count is +30/x0, the same count taratibu 060-010 recorded.
- `dotnet pack … -c Release --no-build`: `TimeWarp.Ramani.Taratibu.1.0.0-beta.19.nupkg`. The
  nuspec depends on `TimeWarp.Ramani` 1.0.0-beta.19 and `TimeWarp.Taratibu` 1.0.0-beta.18, and its
  repository URL is timewarp-ramani.
- `ganda repo audit`: passes all checks.
- Line cap: the largest new file is `tests/.../journal/task-phase-journal.traces.cs` at 453 lines,
  which is under 500. The baseline did not change.
- Release pipeline: no file lists package ids by hand (searched workflow and tools), so the new
  packable project is picked up automatically.

## Goal restatement check

`## Goal (implementer restatement)` matches the task description and checklist. The one
narrowing is that the restatement pins beta.18 where the task allows "or newer". That fits the
task, because beta.18 is the newest published version. No misread.

## Observations (not findings)

- `TimeWarp.Ramani.Taratibu` now depends on the private `TimeWarp.Taratibu` package. That is the
  same pattern `TimeWarp.Ramani.Pele` → `TimeWarp.Pele` already uses in this repo, so it adds no
  new consumer-restore constraint.
- The open operator step (Actions read on the `TimeWarp.Taratibu` package for `timewarp-ramani`)
  is recorded under Results. Until it is granted, CI restore returns 403. That is an external
  grant, not a code defect.

## Issues

None.
