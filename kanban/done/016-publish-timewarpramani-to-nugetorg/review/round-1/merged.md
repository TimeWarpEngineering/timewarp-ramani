# Round 1 — merged findings
**Date:** 2026-11-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 2 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: readme.md:4
- Description: The packed readme is the repo-root readme. Its relative link to `documentation/refusals-and-exhaustiveness.md` breaks on nuget.org, and its `## Demo` section is for contributors.
- Suggestion: Pack a consumer-facing readme, or make the links absolute.
- Source: general
- Disposition notes: wontfix, decided by the review oracle. The task asked only for "readme in the nupkg", and that is met. This is cosmetic, does not affect restore or publish, and a later version can improve it without a version-scheme change.

### M2 — Severity: nit — Status: wontfix
- File: tools/dev-cli/endpoints/public-package-publish.cs:313
- Description: No automated test covers the refusal of a private id on the nuget.org push.
- Suggestion: Add a test when a dev-cli test project exists.
- Source: general
- Disposition notes: wontfix, decided by the review oracle. The repo has no dev-cli test project, and the guard this replaces was also untested. The allow-list is a two-entry constant. Every CI `dev pack` exercises the positive path. Adding a test project is out of scope for this task.

## Duplicates / conflicts

- None (single reviewer).
