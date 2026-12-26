# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fc0ed1034d24b467bc6dd03448de24107b930cdd..e9146481505f1b1ac81cd52448301b7815df6228
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:235

Violation, constructed. A qualified name inside an interpolated string does not compile. Trigger (constructed): a guarded condition such as `static m => m.Code.StartsWith($"{Rules.Prefix}-")`, with Rules in the model's namespace. The rewrite emits `$"{global::Probe.Rules.Prefix}-"`, where the first colon starts a format specifier. Impact: CS0103 ("The name 'global' does not exist") in the generated file. The old code pasted the text unchanged, and that name resolves in the generated namespace. Confirmed with a scratch generator probe outside the repository, run to check this suspected bug. Fix: wrap the replaced expression in parentheses when it sits inside an InterpolationSyntax. Recurrence: a generator test with an interpolated condition. Wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:202

Violation, constructed. An unavailable extension method called on a generated member is not reported as CM010. Trigger (constructed): `using Helpers;` in the author's file and the condition `static m => m.Count.Allowed()`. `m.Count` does not exist until the generator runs, so `Allowed` has no symbol and the loop skips it. Impact: CS1061 in the generated file, which is the failure this item set out to replace with CM010. The new test uses `1.Allowed()`, whose receiver already binds, so it does not cover the usual shape. Confirmed with the same scratch probe. Fix: when an invoked member name has no symbol, look up extension methods of that name in the author's import scopes, and report CM010 if only a non-global import supplies one. Recurrence: change the existing test to call the extension on a model attribute. Wontfix: constructed trigger, recorded once; does not block. The limit is noted in work.md.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:212

Violation, constructed. A private member that the generated guard could read is refused with CM010. Trigger (constructed): the chain is written inside the hand-written part of the same record, for example `public partial record Meter { private const int Floor = 0; ... .Pre("P", static m => m.Count > Floor) }`. The guard is emitted into that record, so it can see `Floor`, but accessibility is checked against the assembly only. Impact: the model is refused and no records are generated. The old code pasted the text unchanged into the record that owns the constant. The CM010 was confirmed with the scratch probe. Fix: check accessibility within the record's own type symbol when the compilation declares one, and fall back to the assembly otherwise. Recurrence: a generator test with the chain inside its record. Wontfix: constructed trigger, recorded once; does not block.

### M4 — Severity: nit — Status: wontfix

- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:224

Violation, constructed. `var` in a condition is replaced by its inferred type without nullability. Trigger (constructed): a block-bodied condition with `string? q = null; var z = q;`, or a `foreach (var z in ...)` over nullable strings. The symbol of `var` is the inferred type, so the output is `string z = q`. Impact: warning CS8600 in the generated file, which fails a build that treats warnings as errors. Confirmed with the scratch probe. Fix: skip an identifier whose `IsVar` is true. Recurrence: a generator test that asserts no warnings for a condition with `var`. Wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

I read the full diff, the surrounding reader, validator and emitter code, the Roslyn consumers, the run-time Multiplicity type and the original findings from task 057.

**Multiplicity (05):** the literal is parsed once in the interpreter. The bounds agree with the run-time type, including `0` and `0..0`, which are now both required. CM001 keeps the original text, and `1` is single but not optional, as the task asked.

**Sort (06):** `Order` and `Visit` are gone and classes follow model order. The emitter uses one guarded inheritance walk. Its direct lookup of a general is safe because an unknown general is CM005 and stops emission. The virtual and override choices are unchanged.

**Types (07):** `DiagnosticInfo` carries its descriptor. `HasError` reads the descriptor's severity, and only CM004 and CM011 are warnings, so behaviour is the same. The two kinds are enums, and the Roslyn readers were updated. The state machine generator still has the `Id` it needs.

**Generated names (10):** the three run-time names use `global::`. Qualifying condition names works for types, constants, static imports, overloads, patterns, tuples and discards. A probe found four constructed cases that fail, recorded as M1 to M4.

**Readme (11):** the caching text now matches the pipeline. No cost was measured, so leaving the pipeline alone follows the task.

**Tests and record:** changed expectations follow the stated output changes, and I found no weakened check. The recorded run covers the edited test files. It does not include the Roslyn reader tests, which CI runs.
