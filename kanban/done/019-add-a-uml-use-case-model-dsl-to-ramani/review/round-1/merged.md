# Round 1 — merged findings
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
- File: source/timewarp-ramani-usecases/use-case-model-builder.cs:237
- Description: `IsIdentifier` accepts any ASCII identifier, and `UseCaseDiagram.Emit` writes that string as the Mermaid id (`use-case-diagram.cs:41` for actors, and the same for subjects, use cases, and relationship ends). The builder's design says a name is an identifier so Mermaid can use it as an id. Pele's usecase lexer treats a fixed word as a keyword when it is the whole token (`actor`, `systemBoundary`, `style`, `end`, `note`, `for`, `false`, `json`, `classDef`, `class`, `direction`, `true`, `TD`, `TB`, `BT`, `LR`, `RL`, plus case-insensitive `include` and `extend`, and line-start `accTitle` / `accDescr`). `mermaid-emitter.cs` (the pattern this task names) refuses to use a diagram keyword as an id. A model `Build` accepts then emits `usecase-beta` that `parseUsecase` rejects. Extension-point names stay inside note text, so they are not ids. Confirmed with one targeted command, not a build or test run: `bun -e` importing `parseUsecase` from `/tmp/pele-1.13.0/src/diagrams/usecase/parser.ts` (Pele 1.13.0). Reason: check whether identifier names that are usecase keywords emit text Pele rejects. These sources failed to parse: a use case `end` inside `systemBoundary`, `actor end`, a use case `note("note")`, and `actor include`. A non-keyword control (`Post` inside a boundary) parsed.
- Suggestion: Reject those usecase-beta keywords in `RequireIdentifier` for actors, subjects, and use cases (names stay the diagram ids; labels stay free text). Add a builder test that `Actor("end")`, `UseCase("note")`, `Subject("class")`, and `Actor("include")` throw. Keyword list should follow Pele's usecase lexer, including case-insensitive `include` and `extend`.
- Source: general
- Disposition notes: fixed in the round-1 fix pass. `UseCaseModelBuilder.ClaimName` refuses the usecase-beta keywords from Pele 1.13.0's lexer (by case, `include`/`extend` case-insensitive) for actors, subjects, and use cases; test `Names_Given_.NameThatIsADiagramKeyword_Should_Throw`.

### M2 — Severity: suggestion — Status: fixed
- File: documentation/developer/guides/releasing.md:23
- Description: The guide's release set is every `IsPackable` project, then it lists each id. `TimeWarp.Ramani.UseCases` is packable and the readme already says it ships on GitHub Packages only. The guide's list, the GitHub-only paragraph, and the consumer source-mapping sentence still stop at Interactions, Pele, Blazor, and Taratibu (`releasing.md:8`, `:27`, `:83`, `:91`). A reader of this guide will not see the new package.
- Suggestion: Add `TimeWarp.Ramani.UseCases` (GitHub Packages) to the package list and to the consumer mapping sentence. State that it depends only on `TimeWarp.Builder` and stays off nuget.org until it is added to `PublicPackagePublish.NuGetOrgPackageIds`.
- Source: general
- Disposition notes: fixed in the round-1 fix pass. `releasing.md` lists `TimeWarp.Ramani.UseCases` (GitHub Packages), explains it is not in `PublicPackagePublish.NuGetOrgPackageIds`, and adds it to the consumer sentences.

## Duplicates / conflicts

- Single reviewer. M1 and M2 are the two general issues, unchanged.
