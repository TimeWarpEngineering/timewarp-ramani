# Move the Ramani journal adapter (TimeWarp.Ramani.Taratibu) here and consume TimeWarp.Taratibu as a package

## Goal (implementer restatement)

Ramani's journal adapter still lives in timewarp-taratibu. Move it here so the
integration ships with Ramani, and so Taratibu can drop its Ramani code after this
merges.

Bring `source/timewarp-ramani-taratibu` and `tests/timewarp-ramani-taratibu-tests`
from timewarp-taratibu master. A plain copy is enough; record that history stayed
behind. Put both projects in `timewarp-ramani.slnx`. Keep the project references
to `timewarp-ramani` and `timewarp-ramani-generators`. Stop compiling against
Taratibu source: pin `TimeWarp.Taratibu` `1.0.0-beta.18` in `Directory.Packages.props`
and map that id to the `github-timewarp` feed. Only the adapter tests take that
package. Other test projects stay free of it. There is no Taratibu project in
this repo, so do not copy the blanket `ReferenceTaratibu` project reference.

`TimeWarp.Ramani.Taratibu` stays packable. Its version is this repo's
`1.0.0-beta.19`, the next version after beta.18 already published from taratibu.
No new file may exceed 500 lines. Build, the full test suite, and `ganda repo audit`
must pass. The adapter tests must pass with the same count as in taratibu (30,
from taratibu task 060-010) and zero failures.

Steve still has to grant this repo Actions read on the private `TimeWarp.Taratibu`
package. Until that lands, CI restore returns 403. Record that as open. Taratibu
task 071 already waits on this PR before it deletes its copy. The PR number is
written there after the host opens and the PR merges; this walk does not open it.

## Description

timewarp-ramani task 002 moved Ramani here but left the journal adapter
(`source/timewarp-ramani-taratibu`, package `TimeWarp.Ramani.Taratibu`) and its tests
(`tests/timewarp-ramani-taratibu-tests`) in timewarp-taratibu. The reason recorded there
(taratibu 071) was that the newest `TimeWarp.Taratibu` package is beta.10 and lacks the
journal surface. That was wrong: **`TimeWarp.Taratibu` 1.0.0-beta.18** is on the TimeWarp
GitHub Packages feed (published 2026-11-02, tag `v1.0.0-beta.18` @ `4b04da1`).

Verified 2026-11-06 against the beta.18 package and tag:

- The package assembly has `JournalEntry.EventId`, `Timestamp`, `ResultHash`,
  `PreviousEntryHash`, `GateDecision`, and the public static `ProvenanceHash` class.
- The adapter and its tests have no change in taratibu since `v1.0.0-beta.18`; the only
  Taratibu source change since is D2 → Mermaid routine views, which the adapter does not use.
- `TimeWarp.Taratibu` has no `InternalsVisibleTo`, so the adapter uses public API only.

Move the adapter here so Ramani's Taratibu integration lives with Ramani, and Taratibu no
longer carries Ramani code. Taratibu task **071** deletes its copy after this merges.

## Checklist

- [x] Copy from timewarp-taratibu master (with history if practical; plain copy is fine,
      record which): `source/timewarp-ramani-taratibu/**`,
      `tests/timewarp-ramani-taratibu-tests/**`
- [x] Add both to the solution; project references to `timewarp-ramani` /
      `timewarp-ramani-generators` stay project references here
- [x] `PackageReference TimeWarp.Taratibu` `1.0.0-beta.18` (or newer) pinned in
      `Directory.Packages.props`; map `TimeWarp.Taratibu` to `github-timewarp` in
      `nuget.config` package source mapping
- [x] Carry over taratibu's `tests/Directory.Build.props` `ReferenceTaratibu` behaviour only
      as far as the adapter tests need it (here Taratibu is a package, not a project)
- [ ] **Operator step (Steve):** grant this repo Actions read access on the private
      `TimeWarp.Taratibu` package
      (https://github.com/orgs/TimeWarpEngineering/packages/nuget/package/TimeWarp.Taratibu →
      Package settings → Manage Actions access → add `timewarp-ramani`, Read). Without it CI
      fails restore with 403. Record it under Results as open until done.
- [x] `TimeWarp.Ramani.Taratibu` packs and releases from this repo (version continues above
      the beta.18 shipped from taratibu)
- [x] Line cap: new files over 500 lines fail `source-file-line-cap`; split or record in
      `.timewarp/line-cap-baseline.json` only with a reason under Results
- [x] Build, full test suite (adapter tests: same count as in taratibu, 0 failed),
      `ganda repo audit`
- [x] Note the merged PR on taratibu 071 so it can delete its copy
      (071 already waits on this PR and records the number after merge. This walk does not
      open the PR, so the number is not known yet. See Results.)

## Relates to

- timewarp-taratibu 071 (deletes the moved Ramani projects, including this adapter)
- timewarp-ramani 002 (the Ramani move)

## Session

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), from the taratibu 071 premise check
- Implementation: implementer-grok (2026-11-06)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a1b0ce-865c-7e10-84fb-12aad9543bf6, max-turns 500, Done — 2026-11-06T12:32:30Z
- Review oracle: tw-implementation-review, claude (claude-opus-5-5), headless ganda task work,
  effort 3, roster general, turn cap 200 — round 1, disposition clean (2026-11-06)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d19d6cee-810a-41ef-83a0-9df59841bd2f, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-06T12:36:23Z

## Results

Plain copy from timewarp-taratibu master `794f6d9` (no history rewrite). The adapter
trees last changed in taratibu at `b9426af` (task 060-010, 2026-11-02), the same day
`TimeWarp.Taratibu` `1.0.0-beta.18` was published. C# sources are unchanged. The adapter
project references `timewarp-ramani` and takes package `TimeWarp.Taratibu` `1.0.0-beta.18`
from `github-timewarp`. The test project keeps the `timewarp-ramani` and
`timewarp-ramani-generators` project references and takes the same package. Other test
projects do not reference Taratibu. `tests/Directory.Build.props` was not given a blanket
reference.

`TimeWarp.Ramani.Taratibu` is packable at this repo's `1.0.0-beta.19` (shared
`source/Directory.Build.props`), the next version after beta.18 on GitHub Packages.
`dotnet pack -c Release --no-build` wrote
`TimeWarp.Ramani.Taratibu.1.0.0-beta.19.nupkg`. The nuspec depends on
`TimeWarp.Taratibu` `1.0.0-beta.18` and `TimeWarp.Ramani` `1.0.0-beta.19`, and the
repository URL is `https://github.com/TimeWarpEngineering/timewarp-ramani`.
`dev workflow` in this repo is still verify-only (clean, build, test) and does not push
packages. That is the pipeline the other Ramani packages already use. The packable set
under `source/` includes this project, so a later promotion publishes it from here.

No new file is over 500 lines. Nothing was added to `.timewarp/line-cap-baseline.json`.

**Open (Steve):** grant `timewarp-ramani` Actions read on the private `TimeWarp.Taratibu`
package, or CI restore returns 403.
https://github.com/orgs/TimeWarpEngineering/packages/nuget/package/TimeWarp.Taratibu

Taratibu task 071 already says to confirm this PR is merged and to record its number
before deleting `source/timewarp-ramani-taratibu` and `tests/timewarp-ramani-taratibu-tests`.
This walk does not open the PR (host `open-pr`). The number is not known yet.

### How to validate

Smoke:

```bash
./bin/dev build
RAMANI_REQUIRE_MERMAID=1 ./bin/dev test
dotnet pack source/timewarp-ramani-taratibu/timewarp-ramani-taratibu.csproj -c Release --no-build -o /tmp/ramani-009-pack
ganda repo audit
```

Expect:

- Build succeeds. The adapter compiles for `net10.0` and `net11.0` against package
  `TimeWarp.Taratibu` `1.0.0-beta.18`.
- Tests: 568 passed, 0 failed, 0 skipped. `timewarp-ramani-taratibu-tests` is 30 passed,
  0 failed, the same count taratibu task 060-010 recorded.
- `/tmp/ramani-009-pack/TimeWarp.Ramani.Taratibu.1.0.0-beta.19.nupkg` exists.
- `ganda repo audit` passes (38 passed, 0 failed on this walk).
- Local restore needs `read:packages`. `./bin/dev` fills
  `NuGetPackageSourceCredentials_github-timewarp` from `gh auth token` when it is unset.

### Review

- Rounds: 1. Effort 3 (by-diff, 2307 lines). Roster: general.
- Final counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0).
- Disposition: **clean**. No wontfix, no escalation.
- The reviewer re-ran the gates. Build: 0 errors. Tests: 568 passed, 0 failed, with the
  adapter at 30/0. Pack: beta.19 nupkg, dependencies correct. `ganda repo audit`: passes.
  Copy fidelity: `diff -r` against taratibu `794f6d9` shows only the intended csproj changes.
- The open operator grant for CI restore (above) is not a review finding.
- Paths: `review/review-framework.md`, `review/round-1/general.md`,
  `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
