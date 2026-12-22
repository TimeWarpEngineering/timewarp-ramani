# Cap Roslyn package at selected SDK

## Description

Configure Ganda's package-pin currency audit with an SDK-aware ceiling for the exact
`Microsoft.CodeAnalysis.CSharp` package ID. The selected SDK is 11.0.101 (Roslyn 5.12),
and a fresh outdated scan offers CSharp 5.13.0. Ramani's generator projects compile as
Roslyn components loaded by the consumer compiler; the central package comment already
states their compiler supplies Roslyn and the pin must stay at or below the Roslyn version
in the oldest accepted .NET 11 SDK. The packable `TimeWarp.Ramani.Roslyn` reader also
depends on CSharp and accepts Roslyn `Compilation` values.

Use the narrowest rules justified by the package's host compatibility. Do not use the broad
`Microsoft.CodeAnalysis.*` glob: `Microsoft.CodeAnalysis.BannedApiAnalyzers` is pinned to
5.6.0 and has an independent version scheme. Inspect `Microsoft.CodeAnalysis.Analyzers`
separately: it is dev-only and 5.13 is offered, so include it in the ceiling only if package
metadata/build evidence shows that it shares the compiler-version load constraint; otherwise
preserve the independent dev-only update policy and let `ganda repo audit --fix` establish
the correct baseline.

Verify under SDK 11.0.101 that CSharp 5.12.0 is selected and 5.13.0 is deferred by Ganda's
outdated/audit logic and a targeted wave dry-run. Run the repo build, relevant Roslyn and
generator tests, and audit. Do not release a package or launch a wave; do not force a version
bump when only dev-only package pins remain.

## Checklist

- [ ] Inspect all CodeAnalysis pins/references and document the exact compiler-coupled IDs.
- [ ] Add the SDK-aware ceiling to root `.editorconfig`, preserving its existing settings.
- [ ] Verify audit/outdated selection and a no-launch wave preview; confirm CSharp 5.13 is deferred.
- [ ] Run build, relevant generator/Roslyn tests, and audit; record results.
- [ ] Leave package releases and wave execution untouched.

## Session

- Created: 01a29936-4993-7e21-b429-261f61f634d1 (2026-12-22)

## Notes

`Directory.Packages.props` already documents that the consumer compiler supplies
Microsoft.CodeAnalysis for analyzer loading and that this pin must not exceed the oldest
supported SDK's Roslyn. Current SDK 11.0.101 reports Roslyn 5.12.0. The package feed offers
CSharp 5.13.0, so the task makes the existing compatibility rule enforceable by Ganda while
checking analyzer-authoring packages independently.
