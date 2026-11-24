# Round 2 — merged findings
**Date:** 2026-11-25
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-usecases/use-case-model-builder.cs:246
- Description: An actor, subject, or use case named for a Pele usecase-beta keyword was accepted and emitted as a diagram id that `parseUsecase` rejects.
- Suggestion: Refuse those keywords in the builder and test the named cases.
- Source: general (round 1)
- Disposition notes: Fixed in `b518f98`. Round 2 re-read the fix. `ClaimName` refuses the round-1 list (ordinal keywords, `include` and `extend` without regard to case). `Names_Given_.NameThatIsADiagramKeyword_Should_Throw` covers `end`, `note`, `class`, `include`, and `Extend`, and allows `End` and `Note`.

### M2 — Severity: suggestion — Status: fixed
- File: documentation/developer/guides/releasing.md:10
- Description: The releasing guide's package list and consumer sentences omitted packable `TimeWarp.Ramani.UseCases`.
- Suggestion: List it as GitHub Packages, and say it depends only on `TimeWarp.Builder` and stays off nuget.org until it is in `PublicPackagePublish.NuGetOrgPackageIds`.
- Source: general (round 1)
- Disposition notes: Fixed in `b518f98`. Round 2 checked the new paragraph, the package list, and both consumer sentences against the csproj and `NuGetOrgPackageIds`.

## Duplicates / conflicts

- Single reviewer. Round 2 raised no new findings. M1 and M2 stay the stable ids, both fixed.
