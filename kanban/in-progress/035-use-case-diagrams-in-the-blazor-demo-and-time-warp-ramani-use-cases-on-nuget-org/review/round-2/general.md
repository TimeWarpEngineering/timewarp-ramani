# Round 2 — general
**Date:** 2026-11-28
**Scope reviewed:** fix commit 44ae3db (product files) and the `task.md` delta since round 1 (`773517a..HEAD`)

## Summary

The fix pass moves `ledger-use-cases.cs` back from `source/timewarp-ramani-usecases/examples/` to `tests/timewarp-ramani-usecases-tests/examples/` (pure rename, 100% similarity, namespace unchanged), link-compiles it into the demo next to the class examples, updates the `UseCases.razor` and `demo-use-case-models.cs` comments, drops the count from the `pack-command.cs` Design comment, and records `./bin/dev pack` in `## Results` and `### How to validate`. All three round-1 findings are resolved. No new defects in the delta.

## Verification of round-1 findings

- **M1 — fixed.** `samples/ramani-blazor-demo/ramani-blazor-demo.csproj:53-55` adds the `<Compile Include=… Link="examples/ledger-use-cases.cs">` entry in the same item group and style as `ledger-model.cs`, `journal-entry.cs`, `roster-model.cs`. The demo keeps its `ProjectReference` to `timewarp-ramani-usecases` (added in 49b2dbf), which the linked file needs to compile. No `ProjectReference` to the test project. The usecases test project compiles `examples/` by default globbing; the four test files that name `LedgerUseCases` (`pele/ledger-diagram.cs`, `pele/use-case-diagram-snapshots.cs`, `traces/ledger.traces.cs`, `mermaid/use-case-diagram.cs`) are all in that project. `timewarp-ramani-pele-tests` does not name `LedgerUseCases`. `## Results` records the pack check that `lib/net11.0/TimeWarp.Ramani.UseCases.dll` no longer contains `LedgerUseCases`.
- **M2 — fixed.** `tools/dev-cli/endpoints/pack-command.cs:8` now reads "The public nupkgs are checked…".
- **M3 — fixed.** `## Results` "Fix-pass gates" records `./bin/dev pack` with `Packed set verified` and the `TimeWarp.Ramani.UseCases` nupkg passing the public check; `### How to validate` adds `./bin/dev pack` and the expected check items.

## Recorded gates

Fix-pass record: `./bin/dev build` passed (0 errors); usecases tests 45/45 from the built executable; `./bin/dev pack` passed; `ganda repo audit` exit 0. These cover the delta (a file move plus csproj and comment edits). The reviewer ran no build, test, pack, audit, or hook.

## Goal restatement

The implementer edited `## Goal (implementer restatement)` during the fix pass: the acceptance bullet "The ledger example moves into the UseCases package" became "`LedgerUseCases` stays in the use case test project and is link-compiled into the demo", and a pack-check clause was added. The original task Step 4 says "move or share the example so the demo does not reference a test project"; link-compiling is sharing, and the demo does not reference the test project. The restatement matches the task. No misread.

## Issues

None.
