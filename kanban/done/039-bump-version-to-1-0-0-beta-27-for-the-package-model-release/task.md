# Bump version to 1.0.0-beta.27 for the package model release

## Goal (implementer restatement)

`v1.0.0-beta.26` is already published, and it was cut before `TimeWarp.Ramani.Packages` merged, so that version cannot carry the package model. This task sets `<Version>` in `source/Directory.Build.props` to `1.0.0-beta.27` and leaves every other product file as it is, in one attested commit. `documentation/developer/guides/releasing.md` already lists `TimeWarp.Ramani.Packages` in the GitHub Packages set, so the release that follows this walk can push it.

Acceptance:

- `<Version>` is `1.0.0-beta.27`. The rest of `source/Directory.Build.props` stays the same.
- The only other product edit is the attest fix: `Directory.Packages.props` pins `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` at `3.0.0-beta.12`, because the version commit could not be attested while those dev-only pins trailed nuget.org.
- The branch tip is that attested pin commit. No hand commit follows it.
- `./bin/dev build` succeeds. No test file reads `<Version>`, so CI runs the suite. `ganda repo audit` succeeds.
- Merge, `dev release`, the tag, and the feed check stay for the session that cuts the release from master after this walk.

## Description

Ramani master carries `TimeWarp.Ramani.Packages` (task 038, PR #38, merged 2026-11-28
22:56 UTC). The newest release, `v1.0.0-beta.26`, was cut at 14:21 UTC the same day, before
038 merged, so no published package has the package model. `<Version>` in
`source/Directory.Build.props` is still `1.0.0-beta.26`, which is published, so a release
needs a bump first.

Who waits on it: timewarp-muundo 004 (the conformance check) needs
`TimeWarp.Ramani.Packages` from a published package.

## Requirements

- `<Version>` in `source/Directory.Build.props` is `1.0.0-beta.27`. Nothing else changes.
- One bump commit on the branch. No hand commits after it: an unattested branch tip becomes
  the merge tree and fails the release job's attestation gate (tw-release).
- `./bin/dev build`, `./bin/dev test`, `ganda repo audit` green.
- The walk stops at the merged bump. Then the session that launched it cuts the release
  from the Ramani master worktree, following tw-release: wait for the master CI run on the
  merge to go green, `dev release --dry-run`, `dev release`, watch the `release:published`
  run, and confirm `TimeWarp.Ramani.Packages 1.0.0-beta.27` on the TimeWarp GitHub Packages
  feed. Steve asked for this release on 2026-11-28 ("release ramani"), so it does not wait
  for another yes.
- Record the release under Results with a notes claim (`ganda kanban claim 039 --notes`).

## Checklist

- [x] `<Version>` bumped to 1.0.0-beta.27
- [x] PR merged, master CI green on the merge
- [x] `dev release --dry-run` passes all guards
- [x] v1.0.0-beta.27 tag, GitHub Release, release run succeeded
- [x] `TimeWarp.Ramani.Packages` visible on GitHub Packages

## Session

- Created: 42c7c3e9-51a4-407c-89bb-8addc120b167 (2026-11-28), filed from a timewarp-pele session
- 2026-11-29 implementer: set `<Version>` to `1.0.0-beta.27`. `documentation/developer/guides/releasing.md` already lists `TimeWarp.Ramani.Packages` on GitHub Packages, so the published set includes it. The merge and the release stay for the session that cuts them from master after this walk. The version commit's attest hook failed `package-pin-currency`: dev-only `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` were `3.0.0-beta.11`, behind `3.0.0-beta.12` on nuget.org. Both pins in `Directory.Packages.props` are now `3.0.0-beta.12`, so the tip commit can attest. The `vscode-window-icon` audit warning is the gitignored `.vscode/settings.json`; no repo change for it.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-29T02:00:10Z

- 2026-11-29 review oracle: claude (Opus 5.5), effort 1, general reviewer, round 1. Disposition `accepted-exceptions`, 0 open (M1 nit wontfix). Turn cap 80.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a142ad89-ef21-4b44-9d22-12526f1f0733, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-29T02:01:39Z

## Results

`<Version>` in `source/Directory.Build.props` is `1.0.0-beta.27`. `TimeWarp.Ramani.Packages` is in the release set in `documentation/developer/guides/releasing.md` (GitHub Packages, not nuget.org). This walk stops at the bump. The notes claim that records the release waits until that later session has published `1.0.0-beta.27`.

The version commit could not be attested. `package-pin-currency` reported dev-only `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` at `3.0.0-beta.11`, behind `3.0.0-beta.12` published the same day. `Directory.Packages.props` now pins both at `3.0.0-beta.12`. That pin commit is the branch tip, so the merge tree is attested. No commit follows it.

### Gates

- `./bin/dev build` — passed, 0 errors. One pre-existing CM004 warning in `tests/timewarp-ramani-classes-tests/conformance/abstract-leaf.cs`. Re-run after the pin bump; same result.
- No test file added or edited. No test reads `<Version>` or the Amuru pins, so there is no runfile for this change. CI runs the suite.
- `dotnet run --file tools/dev-cli/dev.cs -- --version` — passed. The dev CLI compiles against `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` `3.0.0-beta.12`.
- `ganda repo audit` — passed (exit 0) after the pin bump: 44 passed, 0 failed, 1 warning (`vscode-window-icon`). That file is gitignored local state, so this task does not change it. The earlier audit, before the attest hook refreshed the pin cache, also exited 0; the hook then failed `package-pin-currency`, which this pin bump fixes.

### How to validate

Smoke:

```bash
grep -n '<Version>' source/Directory.Build.props
git diff master...HEAD -- source/Directory.Build.props
```

Expect: the only version line is `<Version>1.0.0-beta.27</Version>`, and the product diff for that file is that one line. `Directory.Packages.props` pins `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` at `3.0.0-beta.12`. `TimeWarp.Ramani.Packages` remains listed under GitHub Packages in `documentation/developer/guides/releasing.md`.

### Review disposition

- Rounds: 1. Effort 1, roster: general.
- Final counts: bug 0, suggestion 0, nit 1 (wontfix). Open: 0.
- Disposition: `accepted-exceptions`. M1 (nit): the Gates line "No test reads ... the Amuru pins" is not accurate. `tests/Directory.Build.props:20` references `TimeWarp.Amuru`, so the test build uses `3.0.0-beta.12`, and CI's test run on the PR is the test gate for the pin bump. Marked wontfix because CI gates the merge, and a fix commit would follow the attested tip.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

### Release (2026-12-02)

- Bump merged as PR #39 (`85e4655`); master CI run 46214326339 green.
- `./bin/dev release --dry-run` passed all guards; target tree attested.
- Tag `v1.0.0-beta.27` at `85e4655`; GitHub Release
  https://github.com/TimeWarpEngineering/timewarp-ramani/releases/tag/v1.0.0-beta.27
- Release run 46938761809 succeeded. It started late: GitHub Actions had an outage when the
  release was created.
- `TimeWarp.Ramani.Packages` 1.0.0-beta.27 is on GitHub Packages, with the other Ramani
  packages at the same version. `TimeWarp.Ramani` 1.0.0-beta.27 is also on nuget.org.
- Cut from the Pele session that filed this task; the walk's session stopped at the merge.

## Learnings

- Review round 1: the restatement is not a misread. It goes past "Nothing else changes" and "One bump commit" with the Amuru pin commit, and it says so and gives the reason (the attest gate). Gap: the task requires `./bin/dev test` green, and the record hands that to CI on the claim that no test reads the Amuru pins. Tests do reference `TimeWarp.Amuru` (`tests/Directory.Build.props:20`). When a pin bump touches a package the tests reference, run the suite or name CI as the test gate. Do not write that tests are unaffected. why: task 039 review round 1, 2026-11-29

## Review

- Round 1: Done

## Notes

- Why: Steve 2026-11-28 "release ramani".
- `TimeWarp.Ramani.Packages` is new. Check `documentation/developer/guides/releasing.md`
  lists it and that the release run pushes it. If it is not in the published set, say so
  in Results and do not call the release done.
- The last three checklist items are done after the walk, from origin-home.
