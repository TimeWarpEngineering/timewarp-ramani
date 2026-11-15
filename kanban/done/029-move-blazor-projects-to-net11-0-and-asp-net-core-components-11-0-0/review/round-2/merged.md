# Round 2 — merged findings
**Date:** 2026-11-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: readme.md:29
- Description: Round 1: the readme still named `bin/Release/net10.0/publish/wwwroot` after the demo moved to `net11.0`. Round 2: `readme.md` now names `samples/ramani-blazor-demo/bin/Release/net11.0/publish/wwwroot`. The demo targets `net11.0` and sets no `OutputPath`, `PublishDir`, or `AppendTargetFramework`. Historical kanban notes were left as they were.
- Suggestion: None remaining.
- Source: general
- Disposition notes: Verified fixed on the delta since `a7163f37`. No publish command was run; the path follows the TFM and the absence of an output override.

## Issues

<!-- No new findings. -->

## Duplicates / conflicts

- None. One reviewer. M1 carried from round 1.
