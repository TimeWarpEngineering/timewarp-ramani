## Session

- Implementation: 01a2b450-d747-7410-843e-7e6a25467765 (2026-12-26)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T21:49:00Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ae43e286-4bc1-4e32-ae50-6d94b3df98d2, max-turns 120, artifacts verdict.json — 2026-12-26T21:51:10Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T21:52:39Z

## Goal (implementer restatement)

Give only a release job the right to publish, and run CI for every packed file

- **RR-hosts-01:** Pull request code runs with the permission that can get a NuGet publish key.
- **RR-hosts-04:** Constructed: a merge that changes only packed root files gets no CI run, so it cannot be released.
- **Change:** split `.github/workflows/workflow.yml` into two jobs. Only the release job gets `id-token: write`, and it never builds pull request code. timewarp-pele already has this split.
- **Also:** replace the push `paths` list with `paths-ignore: ['kanban/**']`.
- **Limit:** a pushed branch can still edit the workflow file. Only a GitHub environment named in the NuGet policy stops that. Someone with access to NuGet.org has to set it, and nobody has checked the policy yet.
- **Done when:** a pull request run has no `id-token` permission, and a release still publishes.
- **Where:** `W:51-56`. The workflow has one job, `ci`, and it has `id-token: write` for every event, including `pull_request`.
- **Fix:** copy Pele's split. A `release` job is the only one with `id-token: write` and never builds pull request code. The `ci` job keeps `contents: read`.
- **Where:** `W:15-24`; `.tools/timewarp/dev-cli/dev.jsonc:9-11`.
- **Fix:** replace the push `paths` list with `paths-ignore: ['kanban/**']`. This matches the rule `dev release` uses, and no list has to be kept in step.
- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Confirmed the single privileged job and push allowlist against the current workflow and the three packed inputs in dev.jsonc. Pele uses a third job for invalid confirmation. Ramani fails that request as the first step of read-only CI to keep two jobs.

M1 — Updated the trusted publishing guide to distinguish read-only CI from the release job and list the events that allow NuGet login.

## Results

Pull requests, pushes and manual builds run with read-only contents access. Only the release job can request a NuGet token for a published release, confirmed manual release or login probe. The release guide now documents those permissions and triggers. Pushes to master and main now build for every change outside kanban, including packed root files.

Review disposition: clean after 2 rounds (effort 1, general). M1 (suggestion) fixed; 0 open, 0 wontfix. See `review/review-framework.md` and `review/round-2/merged.md`.

### How to validate

- Smoke — Open a PR changing only readme.md and inspect job permissions. Expect CI with contents read, no OIDC and a skipped release job. After merge expect a Packages-* artifact. A kanban-only push should skip CI.
- Smoke — Inspect release routing without publishing. Expect a published release or confirmed manual release to promote the CI artifact, a probe to stop after login and an unconfirmed release to fail before checkout.
- `./bin/dev build` passed with 283 warnings and zero errors.
- Local Python/PyYAML assertions passed for both permission maps, seven event and input combinations, and the packed paths and kanban exclusion. No production or test files changed.
- No live release or login attempted. The NuGet.org policy remains unverified. Restricting edited branch workflows requires an environment named in that policy.
- `ganda repo audit --fix` passed on both the implementation and M1 fix with 48 checks each, zero failures and warnings for build-code-style and written-paths.
- M1 smoke — Compared the guide with the job conditions and permissions in `workflow.yml`. Expect only `release` to have `id-token: write`. The guide matches. No test files changed or were named in M1.
