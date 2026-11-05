# Round 4 — general
**Date:** 2026-11-06
**Scope reviewed:** fix delta `4841741..e3a6e23` (product files: `source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs`, `tests/timewarp-ramani-classes-tests/generator/class-model-generator.diagnostics.cs`). Effort 1, general reviewer.

## Summary

The fix closes M13. `Hint` now keeps only lowercase ASCII letters and digits as written. It writes `_` as `__` and every other UTF-16 code unit, uppercase letters included, as `_` plus four uppercase hex digits. The only uppercase characters left in a hint are hex digits inside an escape. The positions of `_` do not change under case folding, so the token boundaries are the same in two hints that compare equal under `OrdinalIgnoreCase`. Hex digits and lowercase/digit tokens compare equal only when they are the same value, so two distinct raw keys cannot produce hints that Roslyn treats as equal. The new driver test `CaseOnlyTypeKeys_Should_EmitBoth` uses the round-3 Q2 pair (`A.Foo` and `A.foo`, model `x`). It asserts two hints, both records emitted, no CS8785, and hints that differ under a case-insensitive comparison. The existing `A.B` / `A_B` test was updated to the new hint strings and still passes. The Design region now states the case-insensitive guarantee. The goal restatement for this pass matches M13 and the task. No misread.

Checks: `./bin/dev test` passed 31 tests (0 failed). `ganda repo audit` passed. No other source, test, or doc refers to a hint string (grep for `_002E`, `.g.cs`, `HintName`).

## Issues

None. A hint is now longer when the key has many uppercase letters: each one becomes five characters. That matters only for path length when generated files are written to disk. It is not raised as a finding for the spike.
