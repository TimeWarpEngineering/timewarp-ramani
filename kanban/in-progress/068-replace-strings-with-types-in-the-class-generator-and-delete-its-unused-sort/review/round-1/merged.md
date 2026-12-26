# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fc0ed1034d24b467bc6dd03448de24107b930cdd..e9146481505f1b1ac81cd52448301b7815df6228
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 4 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:235

Violation, constructed. A qualified name inside an interpolated string does not compile. Trigger (constructed): a guarded condition such as `static m => m.Code.StartsWith($"{Rules.Prefix}-")`, with Rules in the model's namespace. The rewrite emits `$"{global::Probe.Rules.Prefix}-"`, where the first colon starts a format specifier. Impact: CS0103 ("The name 'global' does not exist") in the generated file. The old code pasted the text unchanged, and that name resolves in the generated namespace. Confirmed with a scratch generator probe outside the repository, run to check this suspected bug. Fix: wrap the replaced expression in parentheses when it sits inside an InterpolationSyntax. Recurrence: a generator test with an interpolated condition. Wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:202

Violation, constructed. An unavailable extension method called on a generated member is not reported as CM010. Trigger (constructed): `using Helpers;` in the author's file and the condition `static m => m.Count.Allowed()`. `m.Count` does not exist until the generator runs, so `Allowed` has no symbol and the loop skips it. Impact: CS1061 in the generated file, which is the failure this item set out to replace with CM010. The new test uses `1.Allowed()`, whose receiver already binds, so it does not cover the usual shape. Confirmed with the same scratch probe. Fix: when an invoked member name has no symbol, look up extension methods of that name in the author's import scopes, and report CM010 if only a non-global import supplies one. Recurrence: change the existing test to call the extension on a model attribute. Wontfix: constructed trigger, recorded once; does not block. The limit is noted in work.md.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:212

Violation, constructed. A private member that the generated guard could read is refused with CM010. Trigger (constructed): the chain is written inside the hand-written part of the same record, for example `public partial record Meter { private const int Floor = 0; ... .Pre("P", static m => m.Count > Floor) }`. The guard is emitted into that record, so it can see `Floor`, but accessibility is checked against the assembly only. Impact: the model is refused and no records are generated. The old code pasted the text unchanged into the record that owns the constant. The CM010 was confirmed with the scratch probe. Fix: check accessibility within the record's own type symbol when the compilation declares one, and fall back to the assembly otherwise. Recurrence: a generator test with the chain inside its record. Wontfix: constructed trigger, recorded once; does not block.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-ramani-classes-generators-sources/interpreter/operation-interpreter.cs:224

Violation, constructed. `var` in a condition is replaced by its inferred type without nullability. Trigger (constructed): a block-bodied condition with `string? q = null; var z = q;`, or a `foreach (var z in ...)` over nullable strings. The symbol of `var` is the inferred type, so the output is `string z = q`. Impact: warning CS8600 in the generated file, which fails a build that treats warnings as errors. Confirmed with the scratch probe. Fix: skip an identifier whose `IsVar` is true. Recurrence: a generator test that asserts no warnings for a condition with `var`. Wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

I reviewed commit e9146481 against task 068. All five checklist items are done, and nothing blocks the walk. The implementer's restatement matches the task, so there is no misread to record.

I recorded four nits, all in the new code that rewrites names inside Pre and Post conditions (`QualifyCondition`). Each needs a condition that no org model has today: the only guarded models I found are this repository's ledger example and a copy of it in timewarp-jenzi. Under the review rules they are marked wontfix, so the disposition is accepted-exceptions.

- M1 and M3 look like regressions: from reading the old code, which pasted the lambda unchanged, these conditions worked before.
- M4 adds a compiler warning.
- M2 is a gap in the new CM010 check. The implementer's Results claim more than the check does, so I noted the limit in `work.md`.

**What I ran:** one scratch project outside the repository, using the test build output already on disk. It ran eight small conditions through the generator to check the suspected rewrite bug. I did not run the build, the test suite, the audit or the hooks.

**Follow-ups and risks:**
- The recorded tests cover only the 84 Generator-tagged class tests. The two edited Roslyn reader files were compiled but their tests were not recorded as run, so rely on CI for those before merging.
- timewarp-architecture is pinned to the Sources package at beta.36 and reads multiplicities and kinds as strings, including its own `IsMany` parser. It will need code changes when it takes the next version. The task expected this.

I wrote `review/disposition.md` and added a review disposition section to `work.md`. Both are unstaged for the host.
