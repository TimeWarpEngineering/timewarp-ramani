# Round 2 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 1 | 3 | 0 |

## Resolved from round 1

All of these were re-verified against `0df3a1f..6979b8d`. The evidence is in `general.md`.

| ID | Severity | Status | Disposition notes |
|----|----------|--------|-------------------|
| M1 | bug | fixed | Lists are copied at `Build` and `Complete`. A completed nested builder throws. |
| M2 | bug | fixed | Both validators check the part-to-whole upper bound. The type-level rule is described as stricter than UML. |
| M3 | bug | fixed | `virtual`/`override` with `base.Violations()`. Probe P1 compiles across three levels. |
| M4 | bug | fixed | The hint includes the containing type. The sanitizer residual is tracked as M12. |
| M5 | suggestion | fixed | CM010 for a non-lambda configure argument, an unread statement, and an unread call. |
| M6 | suggestion | fixed | The generator uses the shared `CSharpNames` and reports CM007, and nothing is emitted. |
| M7 | suggestion | fixed | The editorconfig is narrowed. Driver tests cover CM002, CM003 and CM004. |
| M8 | suggestion | fixed | The three aggregate questions are in Notes, and the trace Design region points at them. |
| M9 | nit | fixed | Each cycle is one CM003. Multiple generals are CM006. |
| M10 | nit | fixed | The Pele fallback starts at `_c`. |
| M11 | nit | fixed | `using System;` is emitted. |

## Issues

### M12 — Severity: nit — Status: open
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:426
- Description: The hint sanitizer is not injective, because `.` and `_` both become `_`. Type key `A.B` with model `x` and type key `A_B` with model `x` both produce `A_B_x.g.cs`. `AddSource` then throws CS8785, and the generator emits nothing for any chain (probe P7).
- Suggestion: Escape `_` as `__` before mapping other characters, add a stable hash of the raw key, or deduplicate in the output step. Add a driver test with the P7 pair.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- Single reviewer. M12 is the remaining part of M4, so it gets a new id and M4 stays fixed.
