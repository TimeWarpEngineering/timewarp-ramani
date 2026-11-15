# Bump CodeAnalysis.Analyzers, TimeWarp.SourceGenerators, and TimeWarp.Builder

## Description

`ganda nuget outdated` (2026-11-16) lists these non-framework bumps in `Directory.Packages.props`:

| Package | Current | Available | Use |
|---|---|---|---|
| Microsoft.CodeAnalysis.Analyzers | 3.11.0 | 5.12.0 | dev-only, generator project analyzers |
| TimeWarp.SourceGenerators | 1.0.0-beta.11 | 1.0.0-beta.16 | dev-only |
| TimeWarp.Builder | 1.0.0 | 1.1.0 | library, referenced by timewarp-ramani, -classes, -interactions |

`Microsoft.CodeAnalysis.CSharp` 4.14.0 also shows 5.12.0 but is excluded on purpose: the generator's Roslyn reference sets the minimum compiler a consumer must have to load it, and the props comment already says the consumer's compiler supplies it at run time. Leave it unless a Roslyn API is needed.

## Steps

1. Bump the three versions. If `Microsoft.CodeAnalysis.Analyzers` 5.x raises new analyzer diagnostics in the generator projects, fix them rather than suppress.
2. Pele took `TimeWarp.SourceGenerators` beta.16 in its task 041; check that repo's PR for anything the bump required.
3. Review `TimeWarp.Builder` 1.1.0 release notes for behavior changes in the public surface Ramani exposes through its builders.
4. `./bin/dev build`, `./bin/dev test`, `ganda repo audit`.
5. Add a short note to the `Microsoft.CodeAnalysis.CSharp` comment in `Directory.Packages.props` stating the pin is deliberate and names this task, so `ganda nuget outdated` readers know why.

## Checklist

- [ ] Analyzers 5.12.0, SourceGenerators 1.0.0-beta.16, Builder 1.1.0
- [ ] New analyzer findings fixed, none suppressed
- [ ] CodeAnalysis.CSharp pin documented
- [ ] Build, tests, audit green

## Session

- Created: 4791cf15-d6b7-4af4-98f6-e16d3874da55 (2026-11-16)

## Notes

Sibling task 029 handles net11.0 and the ASP.NET Core Components 11.0.0 move.
