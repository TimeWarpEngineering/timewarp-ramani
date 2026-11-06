# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** commit b8e3012 against its parent. The five Ramani generator files named in the task, the partials they became, and `.timewarp/line-cap-baseline.json`.

## Summary

The split is a pure move. Each of MachineEmitter (118 members), MachineInterpreter plus ActivityRole and InterpretedMachine (124), MermaidEmitter (20), and RamaniGenerator (14) has the same member signatures and the same member text as the parent, except two comment-only edits the implementer already recorded. Every new file has `#region Purpose`, every file is under 500 lines (largest is `machine-emitter.activity.cs` at 450), and the five baseline entries are gone. `./bin/dev build`, `./bin/dev test` (660 passed, 0 failed, 0 skipped), and `ganda repo audit` (source-file-line-cap and kebab-path PASS) were re-run in this review.

## Verification

- Class modifiers: `partial` is the only modifier added. Parent declarations were `internal static partial class MachineEmitter` (already partial), `internal static class MermaidEmitter`, `internal sealed class MachineInterpreter`, and `public sealed class RamaniGenerator : IIncrementalGenerator`. The base list and `[Generator(LanguageNames.CSharp)]` stay on the RamaniGenerator anchor. Every partial file is in namespace `TimeWarp.Ramani.Generators`.
- Usings: the only using-line change in the diff is an added `using Microsoft.CodeAnalysis.Text;` in `machine-interpreter.arguments.cs`. No using was removed.
- The two member-text differences are the dropped `// ---- 060-009: submachines ----` banner and the EmitWouldDefer comment moving from above EmitActivitySend onto EmitWouldDefer. No executable line differs.
- Design regions: every non-blank design line from the parent is still present. Added lines are the "Partial files (task 005)" pointers and the "continued from" leads. A handful of blank `//` separator lines were not copied. That is comment layout, not lost design text, and it is not filed as a finding.
- `machine-emitter.activity.cs` is 450 lines because `EmitActivityPump` starts at line 100 and runs to the end of the file. Splitting that member would edit logic. The file is under the 500-line cap, and the over-aim size is recorded in Results. Not filed.
- `wc -l` is a few lines higher than the Results table on some files (for example `machine-emitter.cs` is 341, not 336). All of those files are still under 500. Not filed.
- Instance fields of MachineInterpreter stayed in the anchor file. MermaidEmitter's static regex and keyword sets stayed together. MachineEmitter's split fields are `const`. Nested types moved as whole members. Static initialization order does not change behaviour.

## Issues

No issues raised.
