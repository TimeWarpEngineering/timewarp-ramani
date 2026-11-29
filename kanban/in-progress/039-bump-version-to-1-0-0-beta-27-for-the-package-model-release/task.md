# Bump version to 1.0.0-beta.27 for the package model release

## Goal (implementer restatement)

`v1.0.0-beta.26` is already published, and it was cut before `TimeWarp.Ramani.Packages` merged, so that version cannot carry the package model. This task sets `<Version>` in `source/Directory.Build.props` to `1.0.0-beta.27` and leaves every other product file as it is, in one attested commit. `documentation/developer/guides/releasing.md` already lists `TimeWarp.Ramani.Packages` in the GitHub Packages set, so the release that follows this walk can push it.

Acceptance:

- `<Version>` is `1.0.0-beta.27`. The rest of `source/Directory.Build.props` stays the same.
- No other product file changes. The kitchen record of this task is the only other edit.
- One bump commit on this branch. The commit hook attests it. No later hand commit.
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
- [ ] PR merged, master CI green on the merge
- [ ] `dev release --dry-run` passes all guards
- [ ] v1.0.0-beta.27 tag, GitHub Release, release run succeeded
- [ ] `TimeWarp.Ramani.Packages` visible on GitHub Packages

## Session

- Created: 42c7c3e9-51a4-407c-89bb-8addc120b167 (2026-11-28), filed from a timewarp-pele session
- 2026-11-29 implementer: set `<Version>` to `1.0.0-beta.27`. `documentation/developer/guides/releasing.md` already lists `TimeWarp.Ramani.Packages` on GitHub Packages, so the published set includes it. The merge and the release stay for the session that cuts them from master after this walk. The `vscode-window-icon` audit warning is the gitignored `.vscode/settings.json`; no repo change for it.

## Results

`<Version>` in `source/Directory.Build.props` is `1.0.0-beta.27`. No other product file changed. `TimeWarp.Ramani.Packages` is in the release set in `documentation/developer/guides/releasing.md` (GitHub Packages, not nuget.org). This walk stops at the bump. The notes claim that records the release waits until that later session has published `1.0.0-beta.27`.

### Gates

- `./bin/dev build` — passed, 0 errors. One pre-existing CM004 warning in `tests/timewarp-ramani-classes-tests/conformance/abstract-leaf.cs`.
- No test file added or edited. No test reads `<Version>`, so there is no runfile for this change. CI runs the suite.
- `ganda repo audit` — passed (exit 0): 44 passed, 0 failed, 1 warning (`vscode-window-icon`). That file is gitignored local state, so this task does not change it.

### How to validate

Smoke:

```bash
grep -n '<Version>' source/Directory.Build.props
git diff master...HEAD -- source/Directory.Build.props
```

Expect: the only version line is `<Version>1.0.0-beta.27</Version>`, and the product diff for that file is that one line. `TimeWarp.Ramani.Packages` remains listed under GitHub Packages in `documentation/developer/guides/releasing.md`.

## Notes

- Why: Steve 2026-11-28 "release ramani".
- `TimeWarp.Ramani.Packages` is new. Check `documentation/developer/guides/releasing.md`
  lists it and that the release run pushes it. If it is not in the published set, say so
  in Results and do not call the release done.
- The last three checklist items are done after the walk, from origin-home.
