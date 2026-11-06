# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** commit de30872 against its parent. `tests/timewarp-ramani-tests/generator/ramani-generator.submachine-diagnostics.cs`, the two partials it gained, and `.timewarp/line-cap-baseline.json`.

## Summary

The split is a pure move. `SubmachineDiagnostics_Given_` is a `public partial class` over three files. All 23 test methods keep their names, and every non-blank line of the old class body is still present with the same text. Each file has `#region Purpose`, the Design region is unchanged and stays with the shared fixtures, and every file is under 500 lines (208, 178, and 136). The baseline entry for the original file is gone. `./bin/dev build`, `./bin/dev test` (660 passed, 0 failed, 0 skipped), and `ganda repo audit` (source-file-line-cap and kebab-path PASS) were re-run in this review.

## Verification

- Class shape: the only declaration change is `public class` to `public partial class`. `[TestTag("Generator")]` and the single `[ModuleInitializer]` `Register` stay on the anchor file. All three parts are `namespace RamaniGeneratorTests`. The SDK-style test project includes the new `.cs` files without a csproj edit.
- Body text: the non-blank lines of the parent class body (413 lines) are a subset of the three new files, with matching multiplicity. The only added lines are the per-file Purpose headers, the rewritten anchor Purpose, `namespace`, `using System.Text.RegularExpressions` (still only on the anchor, which is the file that uses `Regex`), `[TestTag]`, and the `partial` class wrappers. No executable line differs.
- Methods: the same 23 `public static async Task` names, none duplicated, none added, none dropped. `HistoryHolder` moved with the two history tests that use it. `Child`, `Parent`, `Source`, and the helpers stayed on the anchor and remain visible to the other parts.
- Design: the three Design lines are byte-identical to the parent and describe the shared Child/Parent fixtures, so they stay on the anchor. Each other file's Purpose points back there. That matches the split rule to move matching Design content with the code it describes.
- Purpose: the anchor Purpose was rewritten to name the three files. The diagnostic catalog from the parent Purpose is now in the partial Purposes (SM017, SM018, SM021, SM023, SM003, SM001 on `.connection-points.cs`; SM025, shallow history, and SM022 on `.scope.cs`). The parent clause about a machine with no connection points keeping its earlier emitted surface is not asserted by any test in this class; the same rule is recorded on `machine-model.cs`. Not filed.
- Line counts (`wc -l`): anchor 208, `.connection-points.cs` 178, `.scope.cs` 136. `.scope.cs` is under the 150–400 aim. The aim is guidance; the file is one concern (out-of-scope features, history, and SM022 containment) and is under the 500-line cap. Splitting it further would be by line count. Not filed.
- Baseline: `.timewarp/line-cap-baseline.json` no longer lists `ramani-generator.submachine-diagnostics.cs`. The other three entries are unchanged. JSON parses.

## Issues

No issues raised.
