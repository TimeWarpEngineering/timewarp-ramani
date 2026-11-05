# Round 2 — general
**Date:** 2026-11-06
**Scope reviewed:** the fix delta `0df3a1f..6979b8d` (commit 6979b8d, "fix: keep a built class model stable and check composite owners"), checked against the round-1 findings M1 to M11, the `## Goal (implementer restatement)` and the original task.

## Summary

The fix pass closes all eleven round-1 findings. A built definition holds arrays copied at `Build`, and a completed nested builder throws. CM002 now checks the part-to-whole upper bound in both validators, and the type-level rule is described as stricter than UML. Subclass invariants use `virtual`/`override` with `base.Violations()`. The hint name includes the containing type. CM010 covers non-lambda configure arguments and unread statements or calls. The generator checks C# identifiers through the shared `CSharpNames` source. One residual problem is left on M4: the hint sanitizer maps both `.` and `_` to `_`, so two different type keys can still produce the same hint and crash the generator. That is a new nit, M12. The restatement matches the task, so there is no misread.

## Method

- `./bin/dev test`: 29 tests pass (12 in round 1).
- `ganda repo audit`: passes.
- Behavioral probes in a scratch project at `/tmp/review-001-probe2`, outside the product tree. The project references the DLLs from the test build and runs the generator in process with `CSharpGeneratorDriver`, plus the runtime builder:
  - P1, three levels A(inv) → B(no inv) → C(inv): A emits `virtual`, B has no `Violations`, and sealed C emits `override` with `violations.AddRange(base.Violations())`. The output compiles. M3 is fixed.
  - P2 (A(inv), B(inv), leaf C) and P3 (abstract A(inv), with one child that has an invariant and one that does not) compile with no diagnostics.
  - P4, a block lambda with `var k = 1;`, gives CM010 "configure lambda contains a statement the interpreter does not read" and emits nothing. P6, an enumeration method group, gives CM010 and emits nothing. M5 is fixed.
  - P8 accepts a part-to-whole end of `0..1`. P9 rejects `1..2` with CM002 in the generator. The runtime rejects `1..2` with CM002 and builds `0..1`. M2 is fixed.
  - A three-class cycle at runtime throws one CM003 ("through 'A'"). M9 is fixed.
  - `def.Classes` is a `ModelClass[]` snapshot. M1 is fixed. A caller could still cast it back and mutate it, which is ordinary for `IReadOnlyList` over an array and is not raised.
  - P7, namespace `A` type `B` with `Named("x")` and global type `A_B` with `Named("x")`: CS8785 `The hintName 'A_B_x.g.cs' ... must be unique`, and the generator emits nothing for either chain. This is M12.

## Prior findings re-verified

| ID | Status | Evidence |
|----|--------|----------|
| M1 | fixed | `class-model-builder.cs:176` copies the four lists. `class-builder.cs:110` and `enumeration-builder.cs:81` copy and throw once complete. Tests are in `builder/immutability.cs`. |
| M2 | fixed | `definition-validator.cs:181` and `generator-model-validator.cs:97` check that `End2`/`Multiplicity2` has upper ≤ 1. `End2` is the part's role typed by the whole (`JournalLine.Entry`), so this is the right end. Driver tests `ManyOwners_…` and `OptionalOwner_…` cover it. |
| M3 | fixed | `class-model-emitter.cs:131`, with probe P1 and the driver test `InheritedInvariant_Should_OverrideAndIncludeTheAncestor`. |
| M4 | fixed | `class-model-interpreter.cs:426` adds the type key. Combined with the one-chain-per-type rule (`class-model-generator.cs:81`), raw keys are unique. The sanitizer residual is tracked as M12. |
| M5 | fixed | `class-model-syntax.cs:444`, the `default`/`Done` arms in `class-model-interpreter.cs`, and three CM010 driver tests. |
| M6 | fixed | `generator-model-validator.cs:263`. `csharp-names.cs` is linked into the generator csproj. Driver tests cover a keyword class and a role with a space. |
| M7 | fixed | `.editorconfig` silences only CM001 to CM003, plus CM006 on `generalization.cs`. Driver tests cover CM002, CM003 and CM004. |
| M8 | fixed | task.md Notes record the three aggregate questions, and the Design region in `ledger.traces.cs` points at them. |
| M9 | fixed | `ReportCycles` in both validators reports each cycle once. CM006 is used for multiple generals. |
| M10 | fixed | `class-diagram-writer.cs:133` starts at `_c`. The test is `pele/unsafe-id.cs`. |
| M11 | fixed | `class-model-emitter.cs:53` emits `using System;`. |

## Issues

### Issue 1 — Severity: nit
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:426
- Description: `Hint` turns every non-alphanumeric character, including `_`, into `_`, so different `typeKey + "." + modelName` strings can map to the same hint. For example, `A.B` with `x` and `A_B` with `x` both become `A_B_x`. When that happens, `AddSource` throws (CS8785) and the generator emits nothing for any chain in the compilation (probe P7). This is the failure M4 described, now reachable only through a name collision.
- Suggestion: Make the hint injective. Escape `_` as `__` before mapping other characters to `_`, or add a short stable hash of the raw key, or deduplicate hints in the output step with a numeric suffix. Add a driver test using the P7 pair.
- Status: open
