# Round 3 — general
**Date:** 2026-11-06
**Scope reviewed:** the fix delta `6979b8d..4841741`. The product change is `Hint` in `source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs` and one driver test in `tests/timewarp-ramani-classes-tests/generator/class-model-generator.diagnostics.cs`. The rest of the delta is kanban kitchen text.

## Summary

The fix rewrites the hint sanitizer. ASCII letters and digits stay as they are, `_` becomes `__`, and any other UTF-16 unit becomes `_` plus four uppercase hex digits. That encoding is prefix-free, because a hex digit is never `_`, so as an ordinal string map it is injective. M12's pair (`A.B` and `A_B` with model `x`) now emits both records, and the new driver test covers it. M12 is fixed.

Roslyn compares hint names with `OrdinalIgnoreCase`, though. Two type keys that differ only in letter case still map to hints that Roslyn treats as equal. Then `AddSource` throws, and the generator emits nothing for every chain in the compilation. That is the same failure mode as M12 through a different pair, so it is raised as M13.

## Verification

- `./bin/dev test`: 30 tests pass (one more than round 2, the new `DotAndUnderscoreTypeKeys_Should_EmitBoth`).
- The probes are in a scratch console under `/tmp/review-001-probe3`, outside the product tree. They use the same DLL references as round 2 and run the generator in-process with `CSharpGeneratorDriver`.
  - Q1, the M12 pair `namespace A { class B }` and global `class A_B`, both with model `x`: there is no exception. The hints are `A_002EB_002Ex.g.cs` and `A__B_002Ex.g.cs`, and both `record One` and `record Two` are emitted.
  - Q2 has `namespace A { static class Foo; static class foo }`, both with model `x` and with distinct class names. The run fails with `CS8785 ... ArgumentException: The hintName 'A_002Efoo_002Ex.g.cs' of the added source file must be unique within a generator`, thrown from `AdditionalSourcesCollection.Add` at `class-model-generator.cs:46`. Zero sources are generated.
  - Q3, a generic container `G.H<T>`: the hint is `G_002EH_003CT_003E_002Ex.g.cs` and the record emits.
- `CM007` makes the model name a C# identifier, so it cannot contain `.`. `typeKey + "." + modelName` therefore cannot be confused across different type/model splits. The empty-type-key branch encodes the model name alone, which has no `_002E`, so it stays distinct too.
- Goal restatement compared with the task: the fix-pass paragraph matches round-2 M12, and the original goal text is unchanged. There is no misread.

## Issues

### Issue 1 — Severity: nit
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:428
- Description: `Hint` keeps letter case, but Roslyn's `AdditionalSourcesCollection` compares hint names case-insensitively. In C#, `A.Foo` and `A.foo` are distinct types. When both hold a chain with the same model name, they get hints `A_002EFoo_002Ex.g.cs` and `A_002Efoo_002Ex.g.cs`. `AddSource` treats those as duplicates and throws CS8785, and the generator emits nothing for any chain (probe Q2). The Design region says "distinct keys stay distinct", which is true only under ordinal comparison.
- Suggestion: Make the encoding case-insensitive-safe. One option is to escape uppercase letters (for example as `_` plus hex), keeping in mind that the escape alphabet is uppercase too. Another is to append a short stable hash of the raw key, or to deduplicate with `StringComparer.OrdinalIgnoreCase` in the output step and add a suffix. Add a driver test with the Q2 pair, and correct the Design-region sentence.
- Status: open
