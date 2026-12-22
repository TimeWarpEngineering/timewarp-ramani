## Session

- Filed from Jenzi on 2026-12-22 after inspecting Ramani's generator components, Roslyn reader library, package pins, SDK selection, and outdated candidates.
- Scope follows the central package comment: keep compiler-coupled CSharp at or below SDK Roslyn; decide the analyzer-authoring pin from package evidence.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-22T13:42:41Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 01d7bcbd-eb80-4985-aecc-74bfaf43823f, max-turns 80, artifacts verdict.json — 2026-12-22T13:44:13Z

## Goal (implementer restatement)

Configure Ganda's package-pin currency audit with an SDK-aware ceiling for the exact `Microsoft.CodeAnalysis.CSharp` package ID. The selected SDK is 11.0.101 (Roslyn 5.12), and a fresh outdated scan offers CSharp 5.13.0. Ramani's generator projects compile as Roslyn components loaded by the consumer compiler; the central package comment already states their compiler supplies Roslyn and the pin must stay at or below the Roslyn version in the oldest accepted .NET 11 SDK. The packable `TimeWarp.Ramani.Roslyn` reader also depends on CSharp and accepts Roslyn `Compilation` values.

Use the narrowest rules justified by the package's host compatibility. Do not use the broad `Microsoft.CodeAnalysis.*` glob: `Microsoft.CodeAnalysis.BannedApiAnalyzers` is pinned to 5.6.0 and has an independent version scheme. Inspect `Microsoft.CodeAnalysis.Analyzers` separately: it is dev-only and 5.13 is offered, so include it in the ceiling only if package metadata/build evidence shows that it shares the compiler-version load constraint; otherwise preserve the independent dev-only update policy and let `ganda repo audit --fix` establish the correct baseline.

Verify under SDK 11.0.101 that CSharp 5.12.0 is selected and 5.13.0 is deferred by Ganda's outdated/audit logic and a targeted wave dry-run. Run the repo build, relevant Roslyn and generator tests, and audit. Do not release a package or launch a wave; do not force a version bump when only dev-only package pins remain.

- Inspect all CodeAnalysis pins/references and document the exact compiler-coupled IDs.
- Add the SDK-aware ceiling to root `.editorconfig`, preserving its existing settings.
- Verify audit/outdated selection and a no-launch wave preview; confirm CSharp 5.13 is deferred.
- Run build, relevant generator/Roslyn tests, and audit; record results.
- Leave package releases and wave execution untouched.

## Review

- Round 1: Done

## Notes

- On 2026-12-22 SDK 11.0.101 selected Roslyn 5.12.0. Both generators reference CSharp privately but load in the consumer compiler. The packable Roslyn reader exposes Compilation and references CSharp publicly. The core and classes test projects also reference CSharp. Only CSharp needs the ceiling.
- Both generator projects use Microsoft.CodeAnalysis.Analyzers privately. The 5.13.0 nuspec declares developmentDependency. Reflection over both C# analyzer DLLs showed Microsoft.CodeAnalysis references at 4.12.0. The CSharp analyzer also references Microsoft.CodeAnalysis.CSharp 4.12.0. Neither needs compiler 5.13. BannedApiAnalyzers is a separate private build dependency at 5.6.0.
- Wave discovery reads origin homes. For a preview of the pending changes, an isolated REPOSET_HOME and GANDA_HOME pointed to a temporary Ramani-only snapshot of the tracked worktree files. No live wave or release ran.

## Results

Cap Microsoft.CodeAnalysis.CSharp at the selected SDK's Roslyn version so the consumer compiler can load Ramani generators. Keep analyzer updates independent. The audit left package pins unchanged and its released-version check advanced the source version from 1.0.0-beta.34 to 1.0.0-beta.35.

### How to validate

- Smoke with `ganda nuget outdated --package 'Microsoft.CodeAnalysis.*' --no-cache` and `ganda task wave --reposet ramani --package 'Microsoft.CodeAnalysis.*' --dry-run --verbose` against the Ramani snapshot.
- Expect CSharp 5.12.0 selected and 5.13.0 deferred on SDK 11.0.101. Both commands and the package-pin-currency audit report confirmed this. The preview proposed only Analyzers 5.12.0 to 5.13.0 as dev-only, with zero releases.
- `./bin/dev build` passed before and after the audit version change with 294 warnings and zero errors each time.
- The generator and reader files lack standalone `#if !JARIBU_MULTI` guards. Ran their compiled projects sequentially on both builds. CI also runs these files.
- `tests/timewarp-ramani-tests/bin/Release/net11.0/timewarp-ramani-tests` passed 575/575 on each build.
- `tests/timewarp-ramani-classes-tests/bin/Release/net11.0/timewarp-ramani-classes-tests` passed 219/219 on each build.
- `tests/timewarp-ramani-roslyn-tests/bin/Release/net11.0/timewarp-ramani-roslyn-tests` passed 20/20 on each build.
- `ganda repo audit --fix` passed 46 checks with no failures or warnings and applied the released-version change.
  The final audit passed all 46 checks again with no further changes.

### Review

- Round 1, effort 1, roster `general`. The diff and the recorded gates were read; no build, test or audit was rerun.
- Final counts: 0 open, 0 fixed, 1 wontfix (nit).
- Disposition: `accepted-exceptions`.
- M1 (nit, wontfix): `sdk-roslyn` follows the selected SDK, while the pin comment in `Directory.Packages.props` names the oldest SDK `global.json` accepts (11.0.100, `latestFeature`). Both are Roslyn 5.12 today, and the task asks for the selected-SDK rule. When a later SDK brings a newer Roslyn, raise the `global.json` minimum in the same change that raises the CSharp pin.
- Files: `review/review-framework.md`, `review/round-1/merged.md`.
