# Round 1 — general
**Date:** 2026-11-28
**Scope reviewed:** branch vs master, all product files in the diff (see review-framework.md), plus the six screenshots under `evidence/`

## Summary

The change adds `TimeWarp.Ramani.UseCases.Pele` (a direct definition → Pele `UseCaseModel` mapping, no mermaid text), a `UseCaseDiagram` Blazor component that mirrors `ClassDiagram` line for line, a `/use-cases` demo page, and puts `TimeWarp.Ramani.UseCases` on the nuget.org list with the docs, workflow comment, and readme updated. The mapping is correct for the ledger model (ids are C# identifiers, so the `edge-N` / `note-N` ids cannot collide), the snapshot and substring tests cover every relationship kind, and the page reads well in light and dark. Risk is low. The one design concern is where the ledger example went: it now ships as public API inside a package that goes to nuget.org for the first time in this release.

The goal restatement matches the task. Step 7 (bump to beta.26) and step 1 (Pele beta.3) were already on master from task 036 (`b22876a`), and `v1.0.0-beta.26` is not tagged yet, so a release can still follow. No misread.

## Issues

### Issue 1 — Severity: suggestion
- File: source/timewarp-ramani-usecases/examples/ledger-use-cases.cs:14
- Description: The ledger example was moved from the test project into the `TimeWarp.Ramani.UseCases` library, so `TimeWarp.Ramani.UseCases.Examples.LedgerUseCases` becomes a public type in the nupkg. This release is the first that pushes that package to nuget.org, so the sample ships publicly and removing it later is an API removal. The repo already solves "the demo must not reference a test project" another way: the class examples stay in `tests/timewarp-ramani-classes-tests/examples/` and the demo compiles them with `<Compile Include=… Link=…>` (`samples/ramani-blazor-demo/ramani-blazor-demo.csproj:45`). The file's own Design region ("Written first, as the target the DSL must express") is test-side text.
- Suggestion: Move the file back to `tests/timewarp-ramani-usecases-tests/examples/ledger-use-cases.cs` and link-compile it into the demo the same way as `ledger-model.cs` and `roster-model.cs` (keep the `TimeWarp.Ramani.UseCases.Examples` namespace so the usings stay). The usecases tests then use it from their own project again. Update the Results line that says the example moved into the package, and the `demo-use-case-models.cs` Design region.
- Status: open

### Issue 2 — Severity: nit
- File: tools/dev-cli/endpoints/pack-command.cs:8
- Description: The Design comment still says "The two public nupkgs are checked…". There are three now. Every other count in the diff (releasing guide, workflow comment, public-package-publish Design) was updated.
- Suggestion: Say "The public nupkgs" (no count) or "three".
- Status: open

### Issue 3 — Severity: nit
- File: kanban/…/task.md `### How to validate`
- Description: The change to `PublicPackagePublish.AssertPublicNupkg` / `AnalyzerEntryName` (UseCases has no generator DLL) runs only in `dev pack`. Results and How to validate record build, two test suites, and audit, but not a pack run, so the recorded evidence does not show the new public nupkg passing the check. CI's pack step will exercise it.
- Suggestion: Run `./bin/dev pack` once and record that `TimeWarp.Ramani.UseCases` passes the public nupkg check; add that line to How to validate.
- Status: open

## Screenshot notes (no finding)

- Page title "LedgerUseCases" (list name) and the SVG title "ledger" (model name) differ; the class page follows the same list-name / model-name pattern, so this is consistent with the existing demo.
- The condition note's text runs close to the note's right edge in the captures. The capture machine draws a DejaVu-like face, not Arial/Liberation Sans, so the measured widths are tighter there than on a machine with the pinned font. Not caused by this diff.
