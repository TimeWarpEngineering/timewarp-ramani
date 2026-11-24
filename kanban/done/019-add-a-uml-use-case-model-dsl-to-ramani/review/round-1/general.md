# Round 1 — general
**Date:** 2026-11-25
**Scope reviewed:** branch `task/019-add-a-uml-use-case-model-dsl-to-ramani` vs `master`. `TimeWarp.Ramani.UseCases` builder, UML types, `DefinitionValidator` (UC001–UC008), `UseCaseDiagram.Emit`, `UseCaseTrace`, ledger example and tests, readme, glossary, releasing guide.

## Summary

The package matches the task: fluent `UseCaseModel.Named` … `Build` yields an immutable `UseCaseModelDefinition`, `uml/` has one file per type, UC001–UC008 each have a failing input, the ledger example (Bookkeeper, Auditor specializing ReadOnlyUser, Ledger, Post includes, Close Period extends at period closed, plus View Ledger so the read-only actor has a start) builds clean, and trace tests play it. `UseCaseDiagram.Emit` matches Pele's `usecase-beta` grammar for that fixture (`A ..> : include B`, `systemBoundary`, `--|>`). Recorded gates cover build, the 41 new tests, and audit. Two gaps: element names that are usecase keywords emit text Pele rejects, and the release guide's package list omits the new packable id.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-usecases/use-case-model-builder.cs:237
- Description: `IsIdentifier` accepts any ASCII identifier, and `UseCaseDiagram.Emit` writes that string as the Mermaid id (`use-case-diagram.cs:41` for actors, and the same for subjects, use cases, and relationship ends). The builder's design says a name is an identifier so Mermaid can use it as an id. Pele's usecase lexer treats a fixed word as a keyword when it is the whole token (`actor`, `systemBoundary`, `style`, `end`, `note`, `for`, `false`, `json`, `classDef`, `class`, `direction`, `true`, `TD`, `TB`, `BT`, `LR`, `RL`, plus case-insensitive `include` and `extend`, and line-start `accTitle` / `accDescr`). `mermaid-emitter.cs` (the pattern this task names) refuses to use a diagram keyword as an id. A model `Build` accepts then emits `usecase-beta` that `parseUsecase` rejects. Extension-point names stay inside note text, so they are not ids.
- Suggestion: Reject those usecase-beta keywords in `RequireIdentifier` for actors, subjects, and use cases (names stay the diagram ids; labels stay free text). Add a builder test that `Actor("end")`, `UseCase("note")`, `Subject("class")`, and `Actor("include")` throw. Keyword list should follow Pele's usecase lexer, including case-insensitive `include` and `extend`.
- Status: open

### Issue 2 — Severity: suggestion
- File: documentation/developer/guides/releasing.md:23
- Description: The guide's release set is every `IsPackable` project, then it lists each id. `TimeWarp.Ramani.UseCases` is packable and the readme already says it ships on GitHub Packages only. The guide's list, the GitHub-only paragraph, and the consumer source-mapping sentence still stop at Interactions, Pele, Blazor, and Taratibu (`releasing.md:8`, `:27`, `:83`, `:91`). A reader of this guide will not see the new package.
- Suggestion: Add `TimeWarp.Ramani.UseCases` (GitHub Packages) to the package list and to the consumer mapping sentence. State that it depends only on `TimeWarp.Builder` and stays off nuget.org until it is added to `PublicPackagePublish.NuGetOrgPackageIds`.
- Status: open
