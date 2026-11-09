# Round 1 — merged findings
**Date:** 2026-11-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: readme.md:29
- Description: The readme's publish command `dotnet publish -c Release --project samples/ramani-blazor-demo` fails on the pinned SDK (`MSB1001: Unknown switch. Switch: --project`). `dotnet publish` takes the project only as a positional argument.
- Suggestion: Change it to `dotnet publish samples/ramani-blazor-demo -c Release`. The reviewer verified this form: 0 warnings, trimmed, compressed output. Optionally name the output path `samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`.
- Source: general
- Disposition notes: Fixed on this task. `readme.md` now uses `dotnet publish samples/ramani-blazor-demo -c Release` and names `samples/ramani-blazor-demo/bin/Release/net10.0/publish/wwwroot`.

## Duplicates / conflicts

- None (single reviewer).

## Plan alignment

The `## Goal (implementer restatement)` matches the original task. It keeps the same pages, the same publish, compression, and AOT conditions, the same Pages decision options, and the same readme step. Task 020 not having landed is consistent with the task's Notes. No misread was found.
