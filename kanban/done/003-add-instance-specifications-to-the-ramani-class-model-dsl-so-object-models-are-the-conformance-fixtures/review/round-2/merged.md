# Round 2 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes/definition-validator.cs:300
- Description: Round 1: `Materialize` assigned every lineage member, and a subclass could reuse a general's attribute or role name, which compiled to CS1912. `FindEnd` could bind a general's end ahead of a specific one. Round 2 re-checked the fix. CM007 now rejects that redeclaration in the runtime validator and the generator validator. The generator emits nothing for CM007. `FindEnd` walks the ancestry most specific first.
- Suggestion: Closed on this delta. No further change.
- Source: general
- Disposition notes: Verified on `3f82c9b..ca730f8`. Classes suite: 84 passed, 0 failed, including `InheritedMembers_Given_` (four failing inputs) and the generator diagnostics for a redeclared attribute, a redeclared role, and a subclass whose inherited names stay distinct.

## Issues

None.

## Duplicates / conflicts

- No new findings. M1 stays the same id, status fixed.
