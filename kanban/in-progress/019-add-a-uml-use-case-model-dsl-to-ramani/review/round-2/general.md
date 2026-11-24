# Round 2 — general
**Date:** 2026-11-25
**Scope reviewed:** fix delta `58dc5a2..b518f98` (`b518f98`) only. Product files: `source/timewarp-ramani-usecases/use-case-model-builder.cs`, `tests/timewarp-ramani-usecases-tests/builder/names.cs`, `documentation/developer/guides/releasing.md`.

## Summary

The fix pass does what round 1 asked. `ClaimName` refuses an actor, subject, or use case whose name is a Pele 1.13.0 usecase-beta keyword, and `releasing.md` lists `TimeWarp.Ramani.UseCases` as a GitHub Packages id that stays off nuget.org until it is added to `PublicPackagePublish.NuGetOrgPackageIds`. The recorded fix-pass gates cover the change: `./bin/dev build` pass with 0 errors, the built test binary `total: 42, failed: 0`, and `ganda repo audit` pass. This round did not re-run those gates.

The keyword sets match the list in round 1. `DiagramKeywords` is ordinal and holds `accDescr`, `accTitle`, `actor`, `BT`, `class`, `classDef`, `direction`, `end`, `false`, `for`, `json`, `LR`, `note`, `RL`, `style`, `systemBoundary`, `TB`, `TD`, and `true`. `CaseInsensitiveDiagramKeywords` holds `include` and `extend`. That is the same set as Pele 1.13.0 `diagrams/usecase/lexer.ts` `keywordAt`, plus the line-start `accTitle` / `accDescr` forms M1 named. `usecase-beta` cannot be a name: `IsIdentifier` rejects the hyphen before the keyword check. `ClaimName` is the only claim path for actors, subjects, and use cases. Labels and extension-point names stay out of the id check. The emitter still writes those names as the diagram ids, so a refused name never reaches `UseCaseDiagram.Emit`.

`Names_Given_.NameThatIsADiagramKeyword_Should_Throw` covers the cases M1 named (`Actor("end")`, `UseCase("note")`, `Subject("class")`, `Actor("include")`, `UseCase("Extend")`) and the case-sensitive allow (`Actor("End")`, `UseCase("Note")` builds). The first throw's message contains `usecase-beta keyword`.

The releasing paragraph matches the project: `timewarp-ramani-usecases.csproj` is packable and its only package reference is `TimeWarp.Builder`, with no project reference. `PublicPackagePublish.NuGetOrgPackageIds` is still `TimeWarp.Ramani` and `TimeWarp.Ramani.Classes`. The package list and both consumer sentences name UseCases. The following "these four" list is still the Pele and Taratibu packages.

Restatement check: acceptance item 4 now includes the keyword refusal that round 1 said the first restatement dropped. That matches the task's "following the `mermaid-emitter.cs` pattern" as round 1 read it (do not emit a keyword as an id). No further mismatch. The existing `## Learnings` misread stays as the record of the first restatement.

Prior findings:
- M1 (keyword names emit text Pele rejects): fixed. Refusal is in `ClaimName` (`use-case-model-builder.cs:246`), not only in the emitter.
- M2 (releasing guide omits the packable id): fixed. `releasing.md:10`, `:30`, `:86`, and `:94`.

## Issues

None new.
