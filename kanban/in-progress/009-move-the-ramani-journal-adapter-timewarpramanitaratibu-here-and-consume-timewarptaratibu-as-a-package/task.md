# Move the Ramani journal adapter (TimeWarp.Ramani.Taratibu) here and consume TimeWarp.Taratibu as a package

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

- [ ] Copy from timewarp-taratibu master (with history if practical; plain copy is fine,
      record which): `source/timewarp-ramani-taratibu/**`,
      `tests/timewarp-ramani-taratibu-tests/**`
- [ ] Add both to the solution; project references to `timewarp-ramani` /
      `timewarp-ramani-generators` stay project references here
- [ ] `PackageReference TimeWarp.Taratibu` `1.0.0-beta.18` (or newer) pinned in
      `Directory.Packages.props`; map `TimeWarp.Taratibu` to `github-timewarp` in
      `nuget.config` package source mapping
- [ ] Carry over taratibu's `tests/Directory.Build.props` `ReferenceTaratibu` behaviour only
      as far as the adapter tests need it (here Taratibu is a package, not a project)
- [ ] **Operator step (Steve):** grant this repo Actions read access on the private
      `TimeWarp.Taratibu` package
      (https://github.com/orgs/TimeWarpEngineering/packages/nuget/package/TimeWarp.Taratibu →
      Package settings → Manage Actions access → add `timewarp-ramani`, Read). Without it CI
      fails restore with 403. Record it under Results as open until done.
- [ ] `TimeWarp.Ramani.Taratibu` packs and releases from this repo (version continues above
      the beta.18 shipped from taratibu)
- [ ] Line cap: new files over 500 lines fail `source-file-line-cap`; split or record in
      `.timewarp/line-cap-baseline.json` only with a reason under Results
- [ ] Build, full test suite (adapter tests: same count as in taratibu, 0 failed),
      `ganda repo audit`
- [ ] Note the merged PR on taratibu 071 so it can delete its copy

## Relates to

- timewarp-taratibu 071 (deletes the moved Ramani projects, including this adapter)
- timewarp-ramani 002 (the Ramani move)

## Session

- Created: e93afde0-a8e8-4d87-9185-4a1ecd25089e (2026-11-06), from the taratibu 071 premise check
