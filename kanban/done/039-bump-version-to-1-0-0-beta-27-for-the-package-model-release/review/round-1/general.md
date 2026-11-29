# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** branch `task/039-bump-version-to-1-0-0-beta-27-for-the-package` vs `master` (5328fdf, 26a40fb, plus host kanban commits)

## Summary

The change sets `<Version>` in `source/Directory.Build.props` from `1.0.0-beta.26` to
`1.0.0-beta.27` (one line, comment untouched) and bumps the dev-only `TimeWarp.Amuru` and
`TimeWarp.Amuru.Tools` pins in `Directory.Packages.props` from `3.0.0-beta.11` to
`3.0.0-beta.12` so the commit can pass the attest hook's `package-pin-currency` check.
Both edits match the implementer restatement. `documentation/developer/guides/releasing.md`
already says `TimeWarp.Ramani.Packages` goes to GitHub Packages (lines 6 and 10), so the
release can push it. The last product commit is the attested pin commit (26a40fb). Only
host kanban land commits follow it. Risk is low.

The pin bump is a small scope extension past the task's "Nothing else changes" and "One
bump commit". The restatement and Results both state it and give the reason (the attest
gate). It is a deliberate, documented deviation, not a misread.

## Issues

### Issue 1 — Severity: nit
- File: kanban/in-progress/039-bump-version-to-1-0-0-beta-27-for-the-package-model-release/task.md (Results → Gates)
- Description: Results says "No test reads `<Version>` or the Amuru pins". Tests do compile
  against `TimeWarp.Amuru`: `tests/Directory.Build.props:20` has
  `<PackageReference Include="TimeWarp.Amuru" />` and line 23 has a global using. So the pin
  bump does reach the test suite. The task's requirements list `./bin/dev test` green, and
  the record leaves that to CI. Checked with
  `rg -l 'TimeWarp.Amuru' --glob '!**/obj/**' --glob '!**/bin/**' --glob '!kanban/**' .`, to
  test the claim that the pin bump does not reach tests.
- Suggestion: Say that the tests compile against Amuru `3.0.0-beta.12`, and that CI's test
  run on the PR is the test gate for this change.
- Status: open
