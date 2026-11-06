# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** branch vs merge-base `bc162a9` (same as framework)

## Summary

The change copies the Ramani state machine projects from timewarp-taratibu `2556e87d` into
`source/`, `tests/`, and `samples/`, adds them to `timewarp-ramani.slnx`, and brings over the
build plumbing they need: central package versions, `global.json` (SDK 11 RC3), `nuget.config`
with the private `github-timewarp` source for `TimeWarp.Pele`, `tests/Directory.Build.props`,
a dev-cli step that fills the GitHub Packages credential from `gh auth token`, and CI steps for
the SDK, Node, the Mermaid harness, and the restore credential. Risk is low. The copy is exact
apart from a few deliberate edits, and build, test, and pack all succeed.

## What I checked

- **Copy fidelity.** Extracted the eight moved paths from taratibu `2556e87d` with `git archive`
  and ran `diff -rq` against this branch (bin/obj/node_modules excluded). Six files differ. All six
  differences are intended: the repo-root finders in two test fixtures now look for
  `timewarp-ramani.slnx`; the two test csprojs drop `ReferenceTaratibu=false`, because this repo's
  `tests/Directory.Build.props` has no Taratibu reference to opt out of; one comment and the
  `package.json` description no longer mention Taratibu routine flowcharts. No other source
  changed.
- **Build props.** `tests/Directory.Build.props` is taratibu's file without the conditional
  `timewarp-taratibu` ProjectReference. `Directory.Packages.props` matches taratibu's ramani
  entries. `global.json` is the same. The version moves to `1.0.0-beta.19` because beta.18 is
  already published.
- **Taratibu references.** Taratibu is mentioned only in comments (design notes and provenance).
  No project or package reference to Taratibu remains.
- **Goal vs task.** The task allowed the journal adapter to stay in taratibu ("decide during the
  move") and allowed a copy that names the source commit when history cannot be kept. The
  restatement and the Notes do both, and they give the reasons (published
  `TimeWarp.Taratibu` beta.10 has no `ProvenanceHash` and only the old `JournalEntry`; no
  `git-filter-repo`). The checklist item "taratibu-dependent pieces reference the taratibu NuGet
  package" is satisfied because no Taratibu-dependent piece moved, and Notes say so. No misread.
- **Line cap.** Every count in `.timewarp/line-cap-baseline.json` matches the file's current
  line count. The only other tracked files over 500 lines are `.verified.txt` snapshots and
  `package-lock.json`, which are data files and not source.
- **CI.** The workflow changes (SDK install list, Node 24, `npm ci` for the harness,
  `NuGetPackageSourceCredentials_github-timewarp`, `RAMANI_REQUIRE_MERMAID=1`) are the same as
  the steps taratibu already runs at `2556e87d`. `packages: read` is added for the private
  restore. The remaining external dependency is that `TimeWarp.Pele` must grant this repo Actions
  read access. Results already record this, and it cannot be done in code.
- **dev-cli credential fill.** `GitHubPackagesRestore.PrepareAsync` sets the variable only
  when it is unset, so the CI value wins. It never prints the token. If `gh` is missing or fails,
  it does nothing, and a real 401 still shows up in the restore output. The file has Purpose and
  Design regions, follows repo style, and uses Amuru rather than `Process`.
- **Follow-up.** Taratibu task 071 is in `kanban/to-do/`, as Results say.

## Gates run (by this reviewer)

- `dotnet run --file tools/dev-cli/dev.cs -- build`: Build succeeded, 0 warnings, 0 errors.
- `RAMANI_REQUIRE_MERMAID=1 dotnet run --file tools/dev-cli/dev.cs -- test`: 507 passed
  (481 + 26), 0 failed, 0 skipped. The Mermaid harness was installed, so the parse check ran.
- `dotnet pack timewarp-ramani.slnx -c Release --no-build -o <tmp>`: produced
  `TimeWarp.Ramani`, `TimeWarp.Ramani.Pele`, and `TimeWarp.Ramani.Blazor` 1.0.0-beta.19.
  `TimeWarp.Ramani` contains `analyzers/dotnet/cs/TimeWarp.Ramani.Generators.dll`, `readme.md`,
  and `logo.png`.

## Issues

None.
