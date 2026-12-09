# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** delta since round 1 (`74ff912..HEAD`): the RS2008 suppression move, the suppression baseline, and the record-emission design comment, against M1 and M2 and against `## Goal (implementer restatement)`.

## Summary

The fix pass does what round 1 asked. `class-model-diagnostics.cs` disables RS2008 for the whole file, with the reason that these descriptors are not a numbered analyzer release, and all sixteen descriptor constructions (CM001–CM016) sit after that pragma. `timewarp-ramani-classes-generators.csproj` no longer lists RS2008 in `NoWarn`, and that project still references `Microsoft.CodeAnalysis.Analyzers`, so its build is the in-repo check. The baseline moves the one RS2008 site from that csproj onto the shipped file, the same shape as the other file-level pragmas. The design comment and the Results sentence now say the builder test checks the run-time setting, and they cite `RecordsOff_Should_EmitNoSecondType` for the no-second-type proof. That driver test still asserts an empty generated-source list, one hand-written `Domain.Role`, and no `Domain.RoleKind`. The restatement still matches the original task. The global-usings revision stays on the goal and is not a misread. The fix-pass record covers the build (no RS2008), the classes test project (204 passed), and a warnings-as-errors consumer compile of the shipped sources against `Microsoft.CodeAnalysis.CSharp` 5.12.0, including the negative control of 16 RS2008 errors with the pragma removed. No new issue.

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes-generators-sources/diagnostics/class-model-diagnostics.cs:12
- Description: The shipped file now carries `#pragma warning disable RS2008` before any `DiagnosticDescriptor` construction. The generators project dropped RS2008 from `NoWarn` and still references `Microsoft.CodeAnalysis.Analyzers`. `.timewarp/suppression-baseline.json` records one RS2008 on the shipped file and none on the generators csproj. `## Results` records a clean warnings-as-errors consumer build and the 16-error negative control.
- Suggestion: none
- Status: fixed

### M2 — Severity: suggestion — Status: fixed
- File: tests/timewarp-ramani-classes-tests/builder/record-emission.cs:5
- Description: The design comment no longer treats the test-project build as proof that no second type is emitted. It names the two namespaces and points at `RecordsOff_Should_EmitNoSecondType`. The Results line for the builder tests says the same. The runtime assertion on `ClassModelDefinition.RecordEmission` is unchanged. The cited driver test still checks no generated source and a single hand-written `Domain.Role`.
- Suggestion: none
- Status: fixed
