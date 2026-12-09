# Round 2 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes-generators-sources/diagnostics/class-model-diagnostics.cs:12
- Description: Round 1: shipping the diagnostics file dropped the RS2008 suppression, which lived only on the generators csproj, so a consumer that compiles the package with `Microsoft.CodeAnalysis.Analyzers` and warnings as errors did not build. Fix: `#pragma warning disable RS2008` in the shipped file, with the reason these descriptors are not a numbered analyzer release. All sixteen constructions (CM001–CM016) follow the pragma. RS2008 left `timewarp-ramani-classes-generators.csproj` `NoWarn`. The suppression baseline moves that one site onto the shipped file. The fix-pass record says `./bin/dev build` passed with no RS2008, and a net11.0 warnings-as-errors project referencing `Microsoft.CodeAnalysis.CSharp` 5.12.0 compiled the shipped reader with 0 warnings; removing the pragma produced 16 RS2008 errors.
- Suggestion: none remaining
- Source: general
- Disposition notes: fixed in `bf5d838`. Re-verified on the post-fix diff and the updated `## Results` record. Gates were not re-run.

### M2 — Severity: suggestion — Status: fixed
- File: tests/timewarp-ramani-classes-tests/builder/record-emission.cs:5
- Description: Round 1: the design comment and Results claimed the builder test's build proved no second `Role` was emitted, but that chain is `TimeWarp.Ramani.Classes.Tests.Role` and `examples/roles-model.cs` emits `Role` in `TimeWarp.Ramani.Classes.Examples.Profiles`. Fix: the comment and the Results sentence describe the run-time assertion and cite `RecordsOff_Should_EmitNoSecondType`. That driver test still requires an empty generated-source list, one hand-written `Domain.Role`, and no `Domain.RoleKind`.
- Suggestion: none remaining
- Source: general
- Disposition notes: fixed in `bf5d838`. Re-verified on the post-fix diff and the updated `## Results` record.

## Duplicates / conflicts

- One reviewer. Nothing to collapse. No new findings on the fix delta.

## Evidence

No screenshots were listed in the review prompt, and this task folder has no `evidence/` files. None were viewed.
