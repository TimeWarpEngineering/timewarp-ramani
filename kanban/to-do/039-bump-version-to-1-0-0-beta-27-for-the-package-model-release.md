# Bump version to 1.0.0-beta.27 for the package model release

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

- [ ] `<Version>` bumped to 1.0.0-beta.27
- [ ] PR merged, master CI green on the merge
- [ ] `dev release --dry-run` passes all guards
- [ ] v1.0.0-beta.27 tag, GitHub Release, release run succeeded
- [ ] `TimeWarp.Ramani.Packages` visible on GitHub Packages

## Session

- Created: 42c7c3e9-51a4-407c-89bb-8addc120b167 (2026-11-28), filed from a timewarp-pele session

## Notes

- Why: Steve 2026-11-28 "release ramani".
- `TimeWarp.Ramani.Packages` is new. Check `documentation/developer/guides/releasing.md`
  lists it and that the release run pushes it. If it is not in the published set, say so
  in Results and do not call the release done.
- The last three checklist items are done after the walk, from origin-home.
