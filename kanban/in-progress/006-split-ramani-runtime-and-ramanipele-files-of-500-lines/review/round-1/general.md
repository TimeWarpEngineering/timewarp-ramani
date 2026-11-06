# Round 1 — general
**Date:** 2026-11-06
**Scope reviewed:** commit 8a6c165 against its parent. The three runtime and Pele files named in the task, the partials they became, and `.timewarp/line-cap-baseline.json`.

## Summary

The split is a pure move. `StateMachineBuilder`, `StateBuilder`, and `StatementWriter` keep the same class-level member text as the parent once whitespace is collapsed. Every new file has `#region Purpose`, every resulting file is under 500 lines (largest is `statement-writer.cs` at 394), and the three baseline entries are gone. `./bin/dev build`, `./bin/dev test` (660 passed, 0 failed, 0 skipped), and `ganda repo audit` (`source-file-line-cap` and `kebab-path` PASS) were re-run in this review.

## Verification

- Class modifiers: `partial` is the only modifier added on `StateMachineBuilder` and `StateBuilder`. The parent declarations were `public sealed class StateMachineBuilder<TState, TContext> : IBuilder<StateMachineDefinition>` and `public sealed class StateBuilder<TState, TContext> : INestedBuilder<StateMachineBuilder<TState, TContext>>`. `StatementWriter` was already `internal sealed partial class`. The base list stays on the anchor declaration. Every partial repeats `where TState : struct, Enum`. Namespaces are unchanged (`TimeWarp.Ramani` and `TimeWarp.Ramani.Pele`).
- Usings: the only added using lines are `using System.Text.RegularExpressions;` on `statement-writer.ids.cs` and `statement-writer.text.cs`, and a second `using UmlState = TimeWarp.Ramani.Uml.State;` on `statement-writer.text.cs`. No using was removed.
- Member text: a whitespace-collapsed multiset of class-level fragments matches the parent on all three types (0 fragments only on one side). A whitespace-collapsed multiset of non-blank code lines has no losses. The only added code lines are the repeated namespace, constraint, class declaration, and braces. The one indent change is `GuardOf` (4 spaces to 2), which the implementer recorded. It does not change the expression.
- Comments: `StateMachineBuilder` and `StatementWriter` lose no comment lines. `StateBuilder` rewrites `// async (060-008, below).` to name `state-builder.do-activity.cs` and drops two blank `//` separators. Added lines are the file-purpose leads and the pointers in the anchor Design regions. That is comment layout, not lost design text, and it is not filed.
- Design regions: the Build rule text sits with `Build()` in `state-machine-builder.build.cs`. `state-machine-builder.resolve.cs` has Purpose and the inline rule comments that moved with the check methods; it has no separate Design region because those rules are Build's contract. The 060-007, 060-008, and 060-009 Design blocks moved with those members. Not filed.
- Fields stay in the anchor file of each type, so static initializer order does not cross partial files. `Keywords` stays beside the other `StatementWriter` fields. The `[GeneratedRegex]` partial methods `PlainId` and `Whitespace` moved whole, attribute with method.
- `wc -l` matches the Results table. All ten files are under 500. `statement-writer.ids.cs` is 106 lines, under the 150–400 aim, because the id helpers are one concern. The task says to split by responsibility. Not filed.
- Line-cap baseline: the three entries are removed. The remaining entry is the untouched test file `ramani-generator.submachine-diagnostics.cs`, which belongs to task 007.

## Issues

No issues raised.
