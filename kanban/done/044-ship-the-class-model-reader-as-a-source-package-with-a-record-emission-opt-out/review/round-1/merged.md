# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/timewarp-ramani-classes-generators-sources/diagnostics/class-model-diagnostics.cs:15
- Description: Shipping `class-model-diagnostics.cs` as compile content drops the RS2008 suppression, which stays on `timewarp-ramani-classes-generators.csproj` only. The package readme's `Microsoft.CodeAnalysis.CSharp` reference pulls `Microsoft.CodeAnalysis.Analyzers`, and that analyzer warns once per CM descriptor. The in-repo shipped-source test never loads that analyzer. A consumer that treats warnings as errors does not compile the package. Targeted check `dotnet build /tmp/cs0105-check/consumer.csproj` (net11.0, `ImplicitUsings` enable, `Microsoft.CodeAnalysis.CSharp` 5.12.0, the shipped reader sources): no CS0105 from the repeated global usings; 16 RS2008 warnings (CM001–CM016); build exit 0 only because warnings were not errors.
- Suggestion: `#pragma warning disable RS2008` in the shipped diagnostics file, with the existing reason that these are not a numbered analyzer release, and a consumer compile check that references `Microsoft.CodeAnalysis.CSharp` as the readme says and expects no warnings.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: tests/timewarp-ramani-classes-tests/builder/record-emission.cs:7
- Description: The design comment and `## Results` say the builder test's `.Records(RecordEmission.Off)` chain is an end-to-end proof that no second `Role` is emitted, because `examples/roles-model.cs` already emits `Role` in that namespace. The chain lives in `TimeWarp.Ramani.Classes.Tests`. `roles-model.cs` emits `Role` in `TimeWarp.Ramani.Classes.Examples.Profiles`. An ignored `Off` would add `TimeWarp.Ramani.Classes.Tests.Role` and the test project would still compile. The driver test `RecordsOff_Should_EmitNoSecondType` is the proof that no second type is emitted.
- Suggestion: Correct the design comment and the Results sentence. Keep the runtime assertion. Cite the driver test for the no-second-type proof.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed in the review prompt, and this task folder has no `evidence/` files. None were viewed.
